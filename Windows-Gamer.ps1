#requires -Version 5.1
# Windows Gamer | Vigia 2.1. Use o Windows PowerShell de 64 bits.
[CmdletBinding()]
param(
    [ValidateSet('Painel','Diagnostico','Comparar')]
    [string]$Modo = 'Painel',
    [string[]]$Antes,
    [string[]]$Depois
)

$ErrorActionPreference='Stop'
Set-StrictMode -Version 2.0
if(-not [Environment]::Is64BitProcess) { throw 'Use o PowerShell de 64 bits.' }
$vigiaLocal='SYSTEM\CurrentControlSet\Control\DeviceGuard'
$vigiaCi=$vigiaLocal+'\Scenarios\HypervisorEnforcedCodeIntegrity'
$vigiaBackup='SOFTWARE\Vigia\GamerV1'
$vigiaVbs='EnableVirtualizationBasedSecurity'

function Get-VigiaValor([string]$Caminho,[string]$Nome) {
    $chave=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($Caminho)
    if($null -eq $chave) { return $null }
    try { return $chave.GetValue($Nome,$null) } finally { $chave.Dispose() }
}
function Get-VigiaOpcao([string]$Caminho,[string]$Nome) {
    $valor=Get-VigiaValor $Caminho $Nome
    if($null -eq $valor) { return -1 }
    if($valor -isnot [int] -or $valor -notin 0,1) { throw "Formato de configuração não reconhecido em $Nome." }
    return $valor
}

function Get-VigiaEstado {
    $fabricante=Get-VigiaValor 'HARDWARE\DESCRIPTION\System\CentralProcessor\0' 'VendorIdentifier'
    $modelo=Get-VigiaValor 'HARDWARE\DESCRIPTION\System\CentralProcessor\0' 'ProcessorNameString'
    $familia=switch($fabricante) { 'GenuineIntel' {'Intel'} 'AuthenticAMD' {'AMD'} default {'Outro'} }
    $guard=Get-CimInstance -Namespace 'root\Microsoft\Windows\DeviceGuard' -ClassName Win32_DeviceGuard -OperationTimeoutSec 8
    if($null -eq $guard -or $null -eq $guard.VirtualizationBasedSecurityStatus -or $null -eq $guard.SecurityServicesRunning) {
        throw 'O Windows não confirmou o estado das proteções.'
    }
    $ativo=@($guard.SecurityServicesRunning)
    $previsto=@($guard.SecurityServicesConfigured)
    $bloqueios=@()
    foreach($rota in @('SOFTWARE\Policies\Microsoft\Windows\DeviceGuard','SOFTWARE\Microsoft\PolicyManager\current\device\DeviceGuard')) {
        foreach($item in @($vigiaVbs,'HypervisorEnforcedCodeIntegrity','LsaCfgFlags')) {
            if($null -ne (Get-VigiaValor $rota $item)) { $bloqueios+='Política do Device Guard'; break }
        }
    }
    foreach($rota in @($vigiaLocal,$vigiaCi,($vigiaLocal+'\Scenarios\CredentialGuard'))) {
        foreach($item in @('Locked','Mandatory')) {
            if((Get-VigiaValor $rota $item) -gt 0) { $bloqueios+='Bloqueio ou configuração obrigatória' }
        }
    }
    if((Get-VigiaValor 'SYSTEM\CurrentControlSet\Control\Lsa' 'LsaCfgFlags') -in 1,2) { $bloqueios+='Credential Guard configurado' }
    if(@(($ativo+$previsto) | Where-Object { $_ -notin 0,2,7 }).Count -gt 0) { $bloqueios+='Outro serviço do VBS configurado ou ativo' }
    $inicializacao=(Get-CimInstance -ClassName Win32_OperatingSystem -Property LastBootUpTime -OperationTimeoutSec 8).LastBootUpTime
    $copia=Get-VigiaValor $vigiaBackup 'EstadoOriginal'
    $st=[int]$guard.VirtualizationBasedSecurityStatus
    if($st -notin 0,1,2) { $bloqueios+='Estado do VBS desconhecido' }
    $admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    [pscustomobject]@{
        CPU=$modelo.Trim()
        Fabricante=$familia
        VBS=$st
        HVCI=($ativo -contains 2)
        Servicos=($ativo -join ', ')
        PreferenciaVBS=Get-VigiaOpcao $vigiaLocal $vigiaVbs
        PreferenciaHVCI=Get-VigiaOpcao $vigiaCi 'Enabled'
        Inicializacao=$inicializacao.ToUniversalTime().Ticks.ToString()
        Copia=$copia
        Restricao=(($bloqueios | Select-Object -Unique) -join ' · ')
        Administrador=$admin
    }
}

function Get-VigiaOriginal($Copia) {
    if($Copia -isnot [string] -or $Copia -notmatch '^v1\|(-1|0|1)\|(-1|0|1)\|([0-9]{16,19})$') {
        throw 'A cópia local está ausente ou não corresponde ao formato esperado.'
    }
    [pscustomobject]@{ VBS=[int]$Matches[1]; HVCI=[int]$Matches[2]; Boot=$Matches[3] }
}

function Set-VigiaOpcao([string]$Caminho,[string]$Nome,[int]$Valor) {
    if($Valor -notin -1,0,1) { throw 'Preferência inválida.' }
    $chave=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($Caminho,$true)
    if($null -eq $chave) { throw 'O Windows não disponibilizou a chave local.' }
    try {
        if($Valor -eq -1) { $chave.DeleteValue($Nome,$false) }
        else { $chave.SetValue($Nome,$Valor,[Microsoft.Win32.RegistryValueKind]::DWord) }
    } finally { $chave.Dispose() }
    if((Get-VigiaOpcao $Caminho $Nome) -ne $Valor) { throw 'O Windows não confirmou a gravação.' }
}

function Invoke-VigiaMudanca($TelaAnterior,[bool]$Restaurar) {
    $atual=Get-VigiaEstado
    if(-not $atual.Administrador) { throw 'Abra o Vigia como administrador para confirmar essa ação.' }
    if($atual.Restricao) { throw $atual.Restricao }
    foreach($p in 'Copia','PreferenciaVBS','PreferenciaHVCI','Inicializacao','VBS','Servicos') {
        if($atual.$p -cne $TelaAnterior.$p) { throw 'A configuração mudou. Consulte novamente antes de continuar.' }
    }
    foreach($rota in @($vigiaLocal,$vigiaCi)) {
        $acesso=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($rota,$true)
        if($null -eq $acesso) { throw 'O Windows não permite ajustar as duas preferências locais.' }
        $acesso.Dispose()
    }
    if($Restaurar) {
        $salvo=Get-VigiaOriginal $atual.Copia
        if($atual.PreferenciaVBS -notin @(0,$salvo.VBS) -or $atual.PreferenciaHVCI -notin @(0,$salvo.HVCI)) {
            throw 'Houve outra alteração após o início do teste. As preferências atuais foram preservadas.'
        }
        Set-VigiaOpcao $vigiaLocal $vigiaVbs $salvo.VBS
        Set-VigiaOpcao $vigiaCi 'Enabled' $salvo.HVCI
        $k=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($vigiaBackup,$true)
        try { $k.DeleteValue('EstadoOriginal',$false) } finally { $k.Dispose() }
        return
    }
    if($null -ne $atual.Copia) { throw 'Já existe um teste salvo. Restaure a configuração antes de iniciar outro.' }
    if($atual.VBS -ne 2) { throw 'O VBS não está em execução.' }
    $registro='v1|'+$atual.PreferenciaVBS+'|'+$atual.PreferenciaHVCI+'|'+$atual.Inicializacao
    $k=[Microsoft.Win32.Registry]::LocalMachine.CreateSubKey($vigiaBackup)
    try {
        if($null -ne $k.GetValue('EstadoOriginal')) { throw 'Outra janela iniciou um teste.' }
        $k.SetValue('EstadoOriginal',$registro,[Microsoft.Win32.RegistryValueKind]::String)
        if($k.GetValue('EstadoOriginal') -cne $registro) { throw 'Falha ao verificar a cópia local.' }
    } finally { $k.Dispose() }
    try {
        Set-VigiaOpcao $vigiaCi 'Enabled' 0
        Set-VigiaOpcao $vigiaLocal $vigiaVbs 0
    } catch {
        $falha=$_.Exception.Message
        try {
            Set-VigiaOpcao $vigiaLocal $vigiaVbs $atual.PreferenciaVBS
            Set-VigiaOpcao $vigiaCi 'Enabled' $atual.PreferenciaHVCI
        } catch { throw 'A mudança falhou e a reversão foi incompleta. A cópia foi preservada. Use Restaurar.' }
        throw "A mudança falhou. As preferências foram recuperadas e a cópia foi preservada. $falha"
    }
}

function Get-VigiaMediana([double[]]$Valores) {
    $v=@($Valores | Sort-Object)
    $i=[int][math]::Floor($v.Count/2)
    if($v.Count % 2) { return $v[$i] }
    return ($v[$i-1]+$v[$i])/2.0
}
function Read-VigiaCaptura([string]$Arquivo) {
    $cabecalho=Get-Content -LiteralPath $Arquivo -TotalCount 1
    if(-not $cabecalho) { throw 'Captura vazia.' }
    $delim=if($cabecalho.Contains(';')){';'}else{','}
    $intervalos=New-Object 'System.Collections.Generic.List[double]'
    $fonte=$null
    $jogo=$null
    $soma=0.0
    $linha=0
    Import-Csv -LiteralPath $Arquivo -Delimiter $delim | ForEach-Object {
        $linha++
        $registro=$_
        if($linha -eq 1) {
            foreach($coluna in 'Application','ProcessID','SwapChainAddress','MsBetweenPresents') {
                if($registro.PSObject.Properties.Name -notcontains $coluna) { throw "Falta a coluna $coluna no CSV do PresentMon." }
            }
            $jogo=$registro.Application
            if([string]::IsNullOrWhiteSpace($jogo)) { throw 'O CSV não identifica o jogo.' }
            $fonte=$jogo+'|'+$registro.ProcessID+'|'+$registro.SwapChainAddress
        }
        if($fonte -ne ($registro.Application+'|'+$registro.ProcessID+'|'+$registro.SwapChainAddress)) {
            throw 'A captura mistura processos ou filas de apresentação. Exporte apenas o jogo e uma única swap chain por arquivo.'
        }
        $valor=([string]$registro.MsBetweenPresents).Trim().Replace(',','.')
        if($linha -gt 1 -or $valor -notin '','0','NA','N/A') {
            $ms=0.0
            if(-not [double]::TryParse($valor,[Globalization.NumberStyles]::Float,[Globalization.CultureInfo]::InvariantCulture,[ref]$ms) -or
                [double]::IsNaN($ms) -or [double]::IsInfinity($ms) -or $ms -lt 0) { throw "Intervalo inválido na linha $($linha+1)." }
            if($ms -gt 0) { $intervalos.Add($ms); $soma+=$ms }
        }
    }
    if($intervalos.Count -lt 500 -or $soma -lt 30000) { throw 'Cada captura precisa ter ao menos 30 segundos e 500 intervalos válidos.' }
    $intervalos.Sort()
    [pscustomobject]@{
        Jogo=$jogo
        FPS=1000.0*$intervalos.Count/$soma
        P99=$intervalos[[int][math]::Ceiling(0.99*$intervalos.Count)-1]
        Segundos=$soma/1000.0
    }
}
function Compare-VigiaCapturas([string[]]$A,[string[]]$B) {
    if(-not $A -or -not $B -or $A.Count -ne $B.Count) { throw 'Selecione o mesmo número de capturas antes e depois.' }
    $unicos=@(($A+$B) | ForEach-Object { (Get-Item -LiteralPath $_).FullName } | Sort-Object -Unique)
    if($unicos.Count -ne ($A.Count+$B.Count)) { throw 'Cada arquivo só pode participar uma vez.' }
    $a1=@(foreach($c in $A){Read-VigiaCaptura $c})
    $b1=@(foreach($c in $B){Read-VigiaCaptura $c})
    $todas=@($a1+$b1)
    if(@($todas.Jogo | Sort-Object -Unique).Count -ne 1) { throw 'As capturas são de jogos diferentes.' }
    $tempos=$todas.Segundos | Measure-Object -Maximum -Minimum
    if($tempos.Maximum -gt (1.10*$tempos.Minimum)) { throw 'A duração das capturas difere em mais de 10%. Repita com a mesma duração.' }
    $fa=Get-VigiaMediana $a1.FPS
    $fb=Get-VigiaMediana $b1.FPS
    $pa=Get-VigiaMediana $a1.P99
    $pb=Get-VigiaMediana $b1.P99
    $df=100*($fb/$fa-1)
    $dp=100*($pb/$pa-1)
    $nota=if($df -lt -3 -or $dp -gt 3){'Possível regressão. Repita a medição e considere restaurar.'}
        elseif($A.Count -lt 3){'Resultado preliminar. Faça pelo menos três capturas de cada cenário.'}
        elseif($df -lt 0 -or $dp -gt 0){'Há uma piora em pelo menos uma métrica. Repita o teste.'}
        elseif($df -gt 3 -or $dp -lt -3){'Melhora observada nesta amostra. Confira a estabilidade do jogo.'}
        else{'Variação pequena. Não há ganho claro nesta amostra.'}
    [pscustomobject]@{
        Jogo=$a1[0].Jogo
        CapturasPorGrupo=$A.Count
        FpsAntes=[math]::Round($fa,2)
        FpsDepois=[math]::Round($fb,2)
        FpsVariacaoPct=[math]::Round($df,2)
        P99AntesMs=[math]::Round($pa,3)
        P99DepoisMs=[math]::Round($pb,3)
        P99VariacaoPct=[math]::Round($dp,2)
        Resultado=$nota
    }
}
if($Modo -eq 'Comparar') { Compare-VigiaCapturas $Antes $Depois; return }
if($Modo -eq 'Diagnostico') { Get-VigiaEstado; return }

Add-Type -AssemblyName PresentationFramework
[xml]$vigiaXaml=@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 Title="Vigia  ·  Windows Gamer" Width="820" Height="755" MinWidth="710" MinHeight="520"
 WindowStartupLocation="CenterScreen" FontFamily="Segoe UI" FontSize="14" Background="#F3F6FB" Foreground="#162944"
 UseLayoutRounding="True" TextOptions.TextFormattingMode="Display">
 <Window.Resources>
  <Style TargetType="Button">
    <Setter Property="Padding" Value="13,7"/>
    <Setter Property="BorderBrush" Value="#C9D6EA"/><Setter Property="Background" Value="White"/>
    <Setter Property="FontWeight" Value="SemiBold"/><Setter Property="Foreground" Value="#174A9B"/>
    <Setter Property="Margin" Value="0,0,8,0"/><Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="F" CornerRadius="6" Padding="{TemplateBinding Padding}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" Background="{TemplateBinding Background}">
            <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="F" Property="Opacity" Value="0.45"/></Trigger>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="F" Property="BorderBrush" Value="#2E65CF"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="F" Property="Opacity" Value="0.65"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/><Setter Property="LineHeight" Value="21"/></Style>
  <Style TargetType="Border" x:Key="Cartao">
    <Setter Property="Background" Value="White"/><Setter Property="Padding" Value="19,15"/>
    <Setter Property="BorderBrush" Value="#D9E3F1"/><Setter Property="BorderThickness" Value="1"/>
    <Setter Property="CornerRadius" Value="10"/><Setter Property="Margin" Value="0,0,0,12"/>
  </Style>
 </Window.Resources>
 <DockPanel>
  <Border DockPanel.Dock="Top" Background="White" Padding="24,16">
   <DockPanel>
    <Button x:Name="Atualizar" DockPanel.Dock="Right" Content="Verificar agora" VerticalAlignment="Center" Margin="0"/>
    <StackPanel>
     <TextBlock Text="Windows Gamer" FontSize="23" FontWeight="SemiBold" LineHeight="32"/>
     <TextBlock x:Name="Cpu" Foreground="#4F6380"/>
    </StackPanel>
   </DockPanel>
  </Border>
  <ScrollViewer VerticalScrollBarVisibility="Auto">
   <StackPanel Margin="22,15,22,6">
    <Border Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Virtualização e integridade da memória" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock x:Name="Resumo" FontWeight="SemiBold" Foreground="#1356B1" Margin="0,8,0,6"/>
      <TextBlock x:Name="Recado" Foreground="#435977"/>
      <WrapPanel Margin="0,12,0,0">
       <Button x:Name="Testar" Content="Testar sem VBS e HVCI" Background="#1954C5" Foreground="White"/>
       <Button x:Name="Voltar" Content="Restaurar configuração"/>
       <Button x:Name="Core" Content="Isolamento do núcleo   ↗"/>
      </WrapPanel>
     </StackPanel>
    </Border>
    <Border Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Control Flow Guard e CPU" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock x:Name="Fabricante" Margin="0,6,0,7" Foreground="#435977"/>
      <TextBlock Text="Para testar o CFG em um jogo, abra Configurações do programa, escolha o caminho exato do executável e revise apenas o CFG. Registre o valor original para desfazer o teste." Foreground="#435977"/>
      <WrapPanel Margin="0,12,0,0">
       <Button x:Name="Cfg" Content="CFG por aplicativo   ↗"/>
       <Button x:Name="Jogo" Content="Modo de Jogo   ↗"/>
       <Button x:Name="Graficos" Content="Gráficos   ↗"/>
      </WrapPanel>
     </StackPanel>
    </Border>
    <Border Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Comparar desempenho" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock Text="Use a mesma cena e configuração gráfica. Selecione três CSVs do PresentMon por etapa, com pelo menos 30 segundos cada. FPS maior e P99 em milissegundos menor são melhores." Foreground="#435977" Margin="0,6,0,10"/>
      <WrapPanel>
       <Button x:Name="Comparar" Content="Comparar antes e depois"/>
       <Button x:Name="Present" Content="PresentMon   ↗"/>
      </WrapPanel>
      <TextBlock x:Name="Metricas" Margin="0,8,0,0" FontWeight="SemiBold" Foreground="#174A9B" Visibility="Collapsed"/>
     </StackPanel>
    </Border>
   </StackPanel>
  </ScrollViewer>
 </DockPanel>
</Window>
'@
$janelaVigia=[Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $vigiaXaml))
$janelaVigia.Height=[Math]::Min($janelaVigia.Height,[Windows.SystemParameters]::WorkArea.Height-18)
$uiVigia=@{}
foreach($nome in 'Cpu','Resumo','Recado','Fabricante','Testar','Voltar','Core','Cfg','Jogo','Graficos','Present','Atualizar','Comparar','Metricas'){
    $uiVigia[$nome]=$janelaVigia.FindName($nome)
}

function Show-VigiaMensagem([string]$Texto) {
    [void][Windows.MessageBox]::Show($janelaVigia,$Texto,'Windows Gamer','OK','Information')
}
function Update-VigiaTela {
    $uiVigia.Testar.IsEnabled=$false
    $uiVigia.Voltar.IsEnabled=$false
    try {
        $script:vigiaLeitura=Get-VigiaEstado
        $v=$script:vigiaLeitura
        $acesso=if($v.Administrador){'Administrador'}else{'Usuário'}
        $uiVigia.Cpu.Text=$v.CPU+'   ·   '+$acesso
        $estado=@('desativado','configurado e parado','em execução')[$v.VBS]
        $hv=if($v.HVCI){'ativa'}else{'inativa'}
        $uiVigia.Resumo.Text="VBS $estado    ·    Integridade da memória $hv"
        $nomeCpu=switch($v.Fabricante){
            'Intel' {'Intel   ·   Consulte Spectre v2, BHB e RFDS na aba Mitigações de CPU do Vigia.'}
            'AMD' {'AMD   ·   Consulte Spectre v2, Retbleed e Inception na aba Mitigações de CPU do Vigia.'}
            default {'O processador não foi identificado como AMD ou Intel.'}
        }
        $uiVigia.Fabricante.Text=$nomeCpu+' O perfil preserva as mitigações da CPU e a política global do CFG.'
        $aviso='O teste salva as duas preferências locais antes de solicitar a desativação. Reinicie o PC e reabra este painel para verificar o resultado.'
        if($null -ne $v.Copia){
            $anterior=Get-VigiaOriginal $v.Copia
            $aviso=if($v.Inicializacao -eq $anterior.Boot){'Cópia salva. Reinicie o Windows para conferir o efeito das preferências.'}
                elseif($v.VBS -eq 0 -and -not $v.HVCI){'O Windows confirmou que VBS e HVCI estão desativados. A cópia anterior está disponível para restauração.'}
                else{'O Windows ainda informa VBS configurado ou ativo, ou HVCI em execução. O teste não confirmou a desativação completa.'}
        } elseif($v.VBS -ne 2) { $aviso='O VBS já está fora de execução. Não há teste pendente neste computador.' }

        if($v.Restricao){$aviso+=' Ajuste indisponível. '+$v.Restricao}
        elseif(-not $v.Administrador){$aviso+=' Para alterar, abra o Vigia como administrador.'}
        else {
            $uiVigia.Testar.IsEnabled=($v.VBS -eq 2 -and $null -eq $v.Copia)
            $uiVigia.Voltar.IsEnabled=($null -ne $v.Copia)
        }
        $uiVigia.Recado.Text=$aviso
    } catch {
        $uiVigia.Resumo.Text='Leitura indisponível'
        $uiVigia.Recado.Text=$_.Exception.Message
    }
}
function Confirm-VigiaPerfil([bool]$Restaurar) {
    $mensagem=if($Restaurar){'Recuperar os valores anteriores de VBS e integridade da memória e encerrar o teste?'}
    else{'Salvar a configuração atual e solicitar que o Windows desative o VBS e a integridade da memória? Isso reduz a proteção do kernel e pode impedir a abertura de jogos com anticheat. O ajuste permanece até a restauração ou até o Windows mudar a configuração.'}
    $mensagem+=' Reinicie manualmente para aplicar a mudança.'
    if([Windows.MessageBox]::Show($janelaVigia,$mensagem,'Confirmar ajuste','YesNo','Warning','No') -ne 'Yes'){return}
    try {
        Invoke-VigiaMudanca $script:vigiaLeitura $Restaurar
        Show-VigiaMensagem 'Preferências verificadas. Reinicie o computador e confira o estado real no painel.'
    } catch { Show-VigiaMensagem $_.Exception.Message }
    Update-VigiaTela
}

function Select-VigiaCsv([string]$Titulo) {
    $escolha=New-Object Microsoft.Win32.OpenFileDialog
    $escolha.Filter='Capturas do PresentMon (*.csv)|*.csv'
    $escolha.Title=$Titulo
    $escolha.Multiselect=$true
    if($escolha.ShowDialog($janelaVigia)) { return $escolha.FileNames }
}
function Open-VigiaAlvo([string]$Alvo){
    try { Start-Process -FilePath $Alvo } catch { Show-VigiaMensagem $_.Exception.Message }
}
$uiVigia.Testar.Add_Click({Confirm-VigiaPerfil $false})
$uiVigia.Voltar.Add_Click({Confirm-VigiaPerfil $true})
$uiVigia.Atualizar.Add_Click({Update-VigiaTela})
$uiVigia.Core.Add_Click({Open-VigiaAlvo 'windowsdefender://coreisolation'})
$uiVigia.Cfg.Add_Click({Open-VigiaAlvo 'windowsdefender://exploitprotection'})
$uiVigia.Jogo.Add_Click({Open-VigiaAlvo 'ms-settings:gaming-gamemode'})
$uiVigia.Graficos.Add_Click({Open-VigiaAlvo 'ms-settings:display-advancedgraphics'})
$uiVigia.Present.Add_Click({Open-VigiaAlvo 'https://github.com/GameTechDev/PresentMon/releases'})
$uiVigia.Comparar.Add_Click({
    try {
        $baseCsv=@(Select-VigiaCsv 'ANTES  ·  Selecione as capturas de referência')
        if(-not $baseCsv.Count){return}
        $testeCsv=@(Select-VigiaCsv 'DEPOIS  ·  Selecione as capturas do teste')
        if(-not $testeCsv.Count){return}
        $janelaVigia.Cursor=[Windows.Input.Cursors]::Wait
        $uiVigia.Metricas.Visibility='Collapsed'
        $m=Compare-VigiaCapturas $baseCsv $testeCsv
        $uiVigia.Metricas.Text=('{0}   ·   {1} capturas por grupo' -f $m.Jogo,$m.CapturasPorGrupo)+[Environment]::NewLine+
            ('FPS médio   {0} → {1}  ({2}%)      P99   {3} → {4} ms  ({5}%)' -f $m.FpsAntes,$m.FpsDepois,$m.FpsVariacaoPct,$m.P99AntesMs,$m.P99DepoisMs,$m.P99VariacaoPct)+[Environment]::NewLine+$m.Resultado
        $uiVigia.Metricas.Visibility='Visible'
        $uiVigia.Metricas.BringIntoView()
    } catch { Show-VigiaMensagem $_.Exception.Message }
    finally { $janelaVigia.Cursor=$null }
})
Update-VigiaTela
[void]$janelaVigia.ShowDialog()
