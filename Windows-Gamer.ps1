#requires -Version 5.1
# Windows Gamer | WatchBits. Use o Windows PowerShell de 64 bits.
[CmdletBinding()]
param(
    [ValidateSet('Painel','Diagnostico','Comparar')]
    [string]$Modo = 'Painel',
    [string[]]$Antes,
    [string[]]$Depois
)

# As preferências são passadas somente ao processo desta janela.
$script:WatchBitsEN=$env:WATCHBITS_UI_LANG -eq 'en'
$script:WatchBitsDark=$env:WATCHBITS_UI_THEME -eq 'dark'
function Get-WatchBitsTexto([string]$Pt,[string]$En) {
    if($script:WatchBitsEN){return $En}
    return $Pt
}

$ErrorActionPreference='Stop'
Set-StrictMode -Version 2.0
if(-not [Environment]::Is64BitProcess) { throw 'Use o PowerShell de 64 bits.' }
$vigiaLocal='SYSTEM\CurrentControlSet\Control\DeviceGuard'
$vigiaCi=$vigiaLocal+'\Scenarios\HypervisorEnforcedCodeIntegrity'
$vigiaBackup='SOFTWARE\Vigia\GamerV1'
$vigiaVbs='EnableVirtualizationBasedSecurity'

function Get-WatchBitsValor([string]$Caminho,[string]$Nome) {
    $chave=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($Caminho)
    if($null -eq $chave) { return $null }
    try { return $chave.GetValue($Nome,$null) } finally { $chave.Dispose() }
}
function Get-WatchBitsOpcao([string]$Caminho,[string]$Nome) {
    $valor=Get-WatchBitsValor $Caminho $Nome
    if($null -eq $valor) { return -1 }
    if($valor -isnot [int] -or $valor -notin 0,1) { throw (Get-WatchBitsTexto "Formato de configuração não reconhecido em $Nome." "Unrecognized setting format for $Nome.") }
    return $valor
}

function Get-WatchBitsEstado {
    $fabricante=Get-WatchBitsValor 'HARDWARE\DESCRIPTION\System\CentralProcessor\0' 'VendorIdentifier'
    $modelo=Get-WatchBitsValor 'HARDWARE\DESCRIPTION\System\CentralProcessor\0' 'ProcessorNameString'
    $familia=switch($fabricante) { 'GenuineIntel' {'Intel'} 'AuthenticAMD' {'AMD'} default {'Outro'} }
    $guard=Get-CimInstance -Namespace 'root\Microsoft\Windows\DeviceGuard' -ClassName Win32_DeviceGuard -OperationTimeoutSec 8
    if($null -eq $guard -or $null -eq $guard.VirtualizationBasedSecurityStatus -or $null -eq $guard.SecurityServicesRunning) {
        throw (Get-WatchBitsTexto 'O Windows não confirmou o estado das proteções.' 'Windows could not confirm protection status.')
    }
    $ativo=@($guard.SecurityServicesRunning)
    $previsto=@($guard.SecurityServicesConfigured)
    $bloqueios=@()
    foreach($rota in @('SOFTWARE\Policies\Microsoft\Windows\DeviceGuard','SOFTWARE\Microsoft\PolicyManager\current\device\DeviceGuard')) {
        foreach($item in @($vigiaVbs,'HypervisorEnforcedCodeIntegrity','LsaCfgFlags')) {
            if($null -ne (Get-WatchBitsValor $rota $item)) { $bloqueios+=(Get-WatchBitsTexto 'Política do Device Guard' 'Device Guard policy'); break }
        }
    }
    foreach($rota in @($vigiaLocal,$vigiaCi,($vigiaLocal+'\Scenarios\CredentialGuard'))) {
        foreach($item in @('Locked','Mandatory')) {
            if((Get-WatchBitsValor $rota $item) -gt 0) { $bloqueios+=(Get-WatchBitsTexto 'Bloqueio ou configuração obrigatória' 'Lock or required setting') }
        }
    }
    if((Get-WatchBitsValor 'SYSTEM\CurrentControlSet\Control\Lsa' 'LsaCfgFlags') -in 1,2) { $bloqueios+=(Get-WatchBitsTexto 'Credential Guard configurado' 'Credential Guard configured') }
    if(@(($ativo+$previsto) | Where-Object { $_ -notin 0,2,7 }).Count -gt 0) { $bloqueios+=(Get-WatchBitsTexto 'Outro serviço do VBS configurado ou ativo' 'Another VBS service is configured or running') }
    $inicializacao=(Get-CimInstance -ClassName Win32_OperatingSystem -Property LastBootUpTime -OperationTimeoutSec 8).LastBootUpTime
    $copia=Get-WatchBitsValor $vigiaBackup 'EstadoOriginal'
    $st=[int]$guard.VirtualizationBasedSecurityStatus
    if($st -notin 0,1,2) { $bloqueios+=(Get-WatchBitsTexto 'Estado do VBS desconhecido' 'Unknown VBS status') }
    $admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    [pscustomobject]@{
        CPU=$modelo.Trim()
        Fabricante=$familia
        VBS=$st
        HVCI=($ativo -contains 2)
        Servicos=($ativo -join ', ')
        PreferenciaVBS=Get-WatchBitsOpcao $vigiaLocal $vigiaVbs
        PreferenciaHVCI=Get-WatchBitsOpcao $vigiaCi 'Enabled'
        Inicializacao=$inicializacao.ToUniversalTime().Ticks.ToString()
        Copia=$copia
        Restricao=(($bloqueios | Select-Object -Unique) -join ' · ')
        Administrador=$admin
    }
}

function Get-WatchBitsOriginal($Copia) {
    if($Copia -isnot [string] -or $Copia -notmatch '^v1\|(-1|0|1)\|(-1|0|1)\|([0-9]{16,19})$') {
        throw (Get-WatchBitsTexto 'A cópia local está ausente ou não corresponde ao formato esperado.' 'The backup is missing or has an unexpected format.')
    }
    [pscustomobject]@{ VBS=[int]$Matches[1]; HVCI=[int]$Matches[2]; Boot=$Matches[3] }
}

function Set-WatchBitsOpcao([string]$Caminho,[string]$Nome,[int]$Valor) {
    if($Valor -notin -1,0,1) { throw (Get-WatchBitsTexto 'Preferência inválida.' 'Invalid preference.') }
    $chave=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($Caminho,$true)
    if($null -eq $chave) { throw (Get-WatchBitsTexto 'O Windows não disponibilizou a chave local.' 'Windows did not provide access to the local key.') }
    try {
        if($Valor -eq -1) { $chave.DeleteValue($Nome,$false) }
        else { $chave.SetValue($Nome,$Valor,[Microsoft.Win32.RegistryValueKind]::DWord) }
    } finally { $chave.Dispose() }
    if((Get-WatchBitsOpcao $Caminho $Nome) -ne $Valor) { throw (Get-WatchBitsTexto 'O Windows não confirmou a gravação.' 'Windows did not confirm the change.') }
}

function Invoke-WatchBitsMudanca($TelaAnterior,[bool]$Restaurar) {
    $atual=Get-WatchBitsEstado
    if(-not $atual.Administrador) { throw (Get-WatchBitsTexto 'Abra o WatchBits como administrador para confirmar essa ação.' 'Run WatchBits as administrator to confirm this action.') }
    if($atual.Restricao) { throw $atual.Restricao }
    foreach($p in 'Copia','PreferenciaVBS','PreferenciaHVCI','Inicializacao','VBS','Servicos') {
        if($atual.$p -cne $TelaAnterior.$p) { throw (Get-WatchBitsTexto 'A configuração mudou. Consulte novamente antes de continuar.' 'Settings changed. Refresh before continuing.') }
    }
    foreach($rota in @($vigiaLocal,$vigiaCi)) {
        $acesso=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($rota,$true)
        if($null -eq $acesso) { throw (Get-WatchBitsTexto 'O Windows não permite ajustar as duas preferências locais.' 'Windows does not allow changes to both local settings.') }
        $acesso.Dispose()
    }
    if($Restaurar) {
        $salvo=Get-WatchBitsOriginal $atual.Copia
        if($atual.PreferenciaVBS -notin @(0,$salvo.VBS) -or $atual.PreferenciaHVCI -notin @(0,$salvo.HVCI)) {
            throw (Get-WatchBitsTexto 'Houve outra alteração após o início do teste. As preferências atuais foram preservadas.' 'Settings changed after the test started. Current settings have been preserved.')
        }
        Set-WatchBitsOpcao $vigiaLocal $vigiaVbs $salvo.VBS
        Set-WatchBitsOpcao $vigiaCi 'Enabled' $salvo.HVCI
        $k=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($vigiaBackup,$true)
        try { $k.DeleteValue('EstadoOriginal',$false) } finally { $k.Dispose() }
        return
    }
    if($null -ne $atual.Copia) { throw (Get-WatchBitsTexto 'Já existe um teste salvo. Restaure a configuração antes de iniciar outro.' 'A test already exists. Restore the settings before starting another test.') }
    if($atual.VBS -ne 2) { throw (Get-WatchBitsTexto 'O VBS não está em execução.' 'VBS is not running.') }
    $registro='v1|'+$atual.PreferenciaVBS+'|'+$atual.PreferenciaHVCI+'|'+$atual.Inicializacao
    $k=[Microsoft.Win32.Registry]::LocalMachine.CreateSubKey($vigiaBackup)
    try {
        if($null -ne $k.GetValue('EstadoOriginal')) { throw (Get-WatchBitsTexto 'Outra janela iniciou um teste.' 'Another window started a test.') }
        $k.SetValue('EstadoOriginal',$registro,[Microsoft.Win32.RegistryValueKind]::String)
        if($k.GetValue('EstadoOriginal') -cne $registro) { throw (Get-WatchBitsTexto 'Falha ao verificar a cópia local.' 'Failed to verify the local backup.') }
    } finally { $k.Dispose() }
    try {
        Set-WatchBitsOpcao $vigiaCi 'Enabled' 0
        Set-WatchBitsOpcao $vigiaLocal $vigiaVbs 0
    } catch {
        $falha=$_.Exception.Message
        try {
            Set-WatchBitsOpcao $vigiaLocal $vigiaVbs $atual.PreferenciaVBS
            Set-WatchBitsOpcao $vigiaCi 'Enabled' $atual.PreferenciaHVCI
        } catch { throw (Get-WatchBitsTexto 'A mudança falhou e a reversão foi incompleta. A cópia foi preservada. Use Restaurar.' 'Change failed and rollback was incomplete. The backup is still available. Use Restore settings.') }
        throw (Get-WatchBitsTexto "A mudança falhou. As preferências foram recuperadas e a cópia foi preservada. $falha" "Change failed. Settings were restored and the backup was preserved. $falha")
    }
}

function Get-WatchBitsMediana([double[]]$Valores) {
    $v=@($Valores | Sort-Object)
    $i=[int][math]::Floor($v.Count/2)
    if($v.Count % 2) { return $v[$i] }
    return ($v[$i-1]+$v[$i])/2.0
}
function Read-WatchBitsCaptura([string]$Arquivo) {
    $cabecalho=Get-Content -LiteralPath $Arquivo -TotalCount 1
    if(-not $cabecalho) { throw (Get-WatchBitsTexto 'Captura vazia.' 'Empty capture.') }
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
                if($registro.PSObject.Properties.Name -notcontains $coluna) { throw (Get-WatchBitsTexto "Falta a coluna $coluna no CSV do PresentMon." "Missing column $coluna in the PresentMon CSV.") }
            }
            $jogo=$registro.Application
            if([string]::IsNullOrWhiteSpace($jogo)) { throw (Get-WatchBitsTexto 'O CSV não identifica o jogo.' 'The CSV does not identify the game.') }
            $fonte=$jogo+'|'+$registro.ProcessID+'|'+$registro.SwapChainAddress
        }
        if($fonte -ne ($registro.Application+'|'+$registro.ProcessID+'|'+$registro.SwapChainAddress)) {
            throw (Get-WatchBitsTexto 'A captura mistura processos ou filas de apresentação. Exporte apenas o jogo e uma única swap chain por arquivo.' 'The capture mixes processes or swap chains. Each file must contain only the game and a single swap chain.')
        }
        $valor=([string]$registro.MsBetweenPresents).Trim().Replace(',','.')
        if($linha -gt 1 -or $valor -notin '','0','NA','N/A') {
            $ms=0.0
            if(-not [double]::TryParse($valor,[Globalization.NumberStyles]::Float,[Globalization.CultureInfo]::InvariantCulture,[ref]$ms) -or
                [double]::IsNaN($ms) -or [double]::IsInfinity($ms) -or $ms -lt 0) { throw (Get-WatchBitsTexto "Intervalo inválido na linha $($linha+1)." "Invalid interval on line $($linha+1).") }
            if($ms -gt 0) { $intervalos.Add($ms); $soma+=$ms }
        }
    }
    if($intervalos.Count -lt 500 -or $soma -lt 30000) { throw (Get-WatchBitsTexto 'Cada captura precisa ter ao menos 30 segundos e 500 intervalos válidos.' 'Each capture must include at least 30 seconds and 500 valid intervals.') }
    $intervalos.Sort()
    [pscustomobject]@{
        Jogo=$jogo
        FPS=1000.0*$intervalos.Count/$soma
        P99=$intervalos[[int][math]::Ceiling(0.99*$intervalos.Count)-1]
        Segundos=$soma/1000.0
    }
}
function Compare-WatchBitsCapturas([string[]]$A,[string[]]$B) {
    if(-not $A -or -not $B -or $A.Count -ne $B.Count) { throw (Get-WatchBitsTexto 'Selecione o mesmo número de capturas antes e depois.' 'Select the same number of before and after captures.') }
    $unicos=@(($A+$B) | ForEach-Object { (Get-Item -LiteralPath $_).FullName } | Sort-Object -Unique)
    if($unicos.Count -ne ($A.Count+$B.Count)) { throw (Get-WatchBitsTexto 'Cada arquivo só pode participar uma vez.' 'Each file can be used only once.') }
    $a1=@(foreach($c in $A){Read-WatchBitsCaptura $c})
    $b1=@(foreach($c in $B){Read-WatchBitsCaptura $c})
    $todas=@($a1+$b1)
    if(@($todas.Jogo | Sort-Object -Unique).Count -ne 1) { throw (Get-WatchBitsTexto 'As capturas são de jogos diferentes.' 'The captures are from different games.') }
    $tempos=$todas.Segundos | Measure-Object -Maximum -Minimum
    if($tempos.Maximum -gt (1.10*$tempos.Minimum)) { throw (Get-WatchBitsTexto 'A duração das capturas difere em mais de 10%. Repita com a mesma duração.' 'Capture lengths vary by more than 10%. Repeat with the same duration.') }
    $fa=Get-WatchBitsMediana $a1.FPS
    $fb=Get-WatchBitsMediana $b1.FPS
    $pa=Get-WatchBitsMediana $a1.P99
    $pb=Get-WatchBitsMediana $b1.P99
    $df=100*($fb/$fa-1)
    $dp=100*($pb/$pa-1)
    $nota=if($df -lt -3 -or $dp -gt 3){(Get-WatchBitsTexto 'Possível regressão. Repita a medição e considere restaurar.' 'Possible regression. Repeat the measurement and consider restoring settings.')}
        elseif($A.Count -lt 3){(Get-WatchBitsTexto 'Resultado preliminar. Faça pelo menos três capturas de cada cenário.' 'Preliminary result. Record at least three captures for each scenario.')}
        elseif($df -lt 0 -or $dp -gt 0){(Get-WatchBitsTexto 'Há uma piora em pelo menos uma métrica. Repita o teste.' 'At least one metric got worse. Repeat the test.')}
        elseif($df -gt 3 -or $dp -lt -3){(Get-WatchBitsTexto 'Melhora observada nesta amostra. Confira a estabilidade do jogo.' 'This sample shows an improvement. Check game stability.')}
        else{(Get-WatchBitsTexto 'Variação pequena. Não há ganho claro nesta amostra.' 'Small variation. This sample shows no clear gain.')}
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
if($Modo -eq 'Comparar') {
    if($env:WATCHBITS_GAMER_ORIGEM -eq 'PainelIntegrado' -and $env:WATCHBITS_CSV) {
        [Console]::OutputEncoding=[Text.Encoding]::UTF8
        $arquivos=ConvertFrom-Json -InputObject $env:WATCHBITS_CSV
        Compare-WatchBitsCapturas $arquivos.Antes $arquivos.Depois | ConvertTo-Json -Compress
    } else { Compare-WatchBitsCapturas $Antes $Depois }
    return
}
if($Modo -eq 'Diagnostico') { Get-WatchBitsEstado; return }

Add-Type -AssemblyName PresentationFramework
$vigiaMarkup=@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 Title="WatchBits  ·  Windows Gamer" Width="900" Height="918" MinWidth="740" MinHeight="520"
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
    <Style TargetType="ScrollBar">
      <Style.Triggers>
        <Trigger Property="Orientation" Value="Vertical">
          <Setter Property="Width" Value="13"/>
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="ScrollBar">
                <Grid Background="Transparent">
                  <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
                    <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand" Opacity="0" Focusable="False"/></Track.DecreaseRepeatButton>
                    <Track.Thumb><Thumb>
                      <Thumb.Template>
                        <ControlTemplate TargetType="Thumb">
                          <Border Background="#98A7BC" CornerRadius="4" Margin="3,0" Opacity="0.72"/>
                        </ControlTemplate>
                      </Thumb.Template>
                    </Thumb></Track.Thumb>
                    <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand" Opacity="0" Focusable="False"/></Track.IncreaseRepeatButton>
                  </Track>
                </Grid>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Trigger>
      </Style.Triggers>
    </Style>
 </Window.Resources>
 <DockPanel>
  <Border DockPanel.Dock="Top" Background="White" Padding="24,16">
   <DockPanel>
    <Button x:Name="Atualizar" DockPanel.Dock="Right" Content="Verificar VBS" VerticalAlignment="Center" Margin="0"/>
    <StackPanel>
     <TextBlock x:Name="TituloGamer" Text="Windows Gamer" FontSize="23" FontWeight="SemiBold" LineHeight="32"/>
     <TextBlock x:Name="Cpu" Foreground="#4F6380"/>
    </StackPanel>
   </DockPanel>
  </Border>
  <ScrollViewer VerticalScrollBarVisibility="Auto">
   <StackPanel Margin="22,15,22,6">
    <Border x:Name="Grupo0" Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Preparar o jogo" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock x:Name="Sessao" Margin="0,6,0,0" Foreground="#1356B1" FontWeight="SemiBold" Visibility="Collapsed"/>
      <TextBlock Text="Confira a taxa de atualização da tela do jogo. Em Gráficos, revise a GPU e as otimizações para jogos em janela. Se não usa replays, confira a gravação em segundo plano em Capturas." Foreground="#435977" Margin="0,6,0,8"/>
      <WrapPanel>
       <Button x:Name="Jogo" Content="Modo de Jogo   ↗"/>
       <Button x:Name="Graficos" Content="Gráficos   ↗"/>
       <Button x:Name="Monitores" Content="Telas   ↗"/>
       <Button x:Name="Capturas" Content="Capturas   ↗"/>
       <Button x:Name="Energia" Content="Energia   ↗"/>
      </WrapPanel>
     </StackPanel>
    </Border>
    <Border Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Virtualização e integridade da memória" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock x:Name="Resumo" FontWeight="SemiBold" Foreground="#1356B1" Margin="0,8,0,6"/>
      <TextBlock x:Name="Recado" Foreground="#435977"/>
      <WrapPanel Margin="0,12,0,0">
       <Button x:Name="Testar" Content="Testar sem VBS e HVCI" Background="#007F9E" Foreground="White"/>
       <Button x:Name="Voltar" Content="Restaurar configuração"/>
       <Button x:Name="Core" Content="Isolamento do núcleo   ↗"/>
      </WrapPanel>
     </StackPanel>
    </Border>
    <Border x:Name="Grupo1" Style="{StaticResource Cartao}">
     <StackPanel>
      <TextBlock Text="Mitigações de CPU e Control Flow Guard" FontSize="17" FontWeight="SemiBold" LineHeight="24"/>
      <TextBlock x:Name="Fabricante" Margin="0,6,0,7" Foreground="#1356B1" FontWeight="SemiBold"/>
      <TextBlock Text="Reduzir a proteção da CPU afeta todo o Windows e pode não melhorar o jogo. Registre o ponto de partida e compare uma mudança por vez, incluindo o tempo de quadro P99." Foreground="#435977"/>
      <WrapPanel Margin="0,12,0,0">
       <Button x:Name="Cfg" Content="CFG por aplicativo   ↗"/>
       <Button x:Name="RevisarCpu" Content="Revisar mitigações de CPU   →" Visibility="Collapsed"/>
      </WrapPanel>
     </StackPanel>
    </Border>
    <Border x:Name="Grupo2" Style="{StaticResource Cartao}">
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
    if($script:WatchBitsEN){
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Verificar VBS"','Content="Refresh VBS"')
        $vigiaMarkup=$vigiaMarkup.Replace('Text="Virtualização e integridade da memória"','Text="Virtualization and memory integrity"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Testar sem VBS e HVCI"','Content="Test without VBS and HVCI"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Restaurar configuração"','Content="Restore settings"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Isolamento do núcleo   ↗"','Content="Core isolation   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Preparar o jogo"','"Game setup"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Confira a taxa de atualização da tela do jogo. Em Gráficos, revise a GPU e as otimizações para jogos em janela. Se não usa replays, confira a gravação em segundo plano em Capturas."','"Check the refresh rate of your gaming display. Under Graphics, review GPU selection and optimizations for windowed games. If you do not use replays, review background recording under Captures."')
        $vigiaMarkup=$vigiaMarkup.Replace('"Telas   ↗"','"Displays   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Capturas   ↗"','"Captures   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Energia   ↗"','"Power   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Revisar mitigações de CPU   →"','"Review CPU mitigations   →"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Mitigações de CPU e Control Flow Guard"','"CPU mitigations and Control Flow Guard"')
        $vigiaMarkup=$vigiaMarkup.Replace('"Reduzir a proteção da CPU afeta todo o Windows e pode não melhorar o jogo. Registre o ponto de partida e compare uma mudança por vez, incluindo o tempo de quadro P99."','"Reducing CPU protection affects all of Windows and may not improve game performance. Record a baseline and compare one change at a time, including P99 frame time."')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="CFG por aplicativo   ↗"','Content="Per-app CFG   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Modo de Jogo   ↗"','Content="Game Mode   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Gráficos   ↗"','Content="Graphics   ↗"')
        $vigiaMarkup=$vigiaMarkup.Replace('Text="Comparar desempenho"','Text="Compare performance"')
        $vigiaMarkup=$vigiaMarkup.Replace('Text="Use a mesma cena e configuração gráfica. Selecione três CSVs do PresentMon por etapa, com pelo menos 30 segundos cada. FPS maior e P99 em milissegundos menor são melhores."','Text="Use the same scene and graphics settings. Select three PresentMon CSV files per stage, each at least 30 seconds long. Higher FPS and lower P99 in milliseconds are better."')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Comparar antes e depois"','Content="Compare before and after"')
    }
    if($script:WatchBitsDark){
        $vigiaMarkup=$vigiaMarkup.Replace('#F3F6FB','#101820')
        $vigiaMarkup=$vigiaMarkup.Replace('#162944','#EFF6FF')
        $vigiaMarkup=$vigiaMarkup.Replace('#C9D6EA','#445978')
        $vigiaMarkup=$vigiaMarkup.Replace('#174A9B','#A8CCFF')
        $vigiaMarkup=$vigiaMarkup.Replace('#2E65CF','#8CACED')
        $vigiaMarkup=$vigiaMarkup.Replace('#D9E3F1','#31435B')
        $vigiaMarkup=$vigiaMarkup.Replace('#98A7BC','#9AADCD')
        $vigiaMarkup=$vigiaMarkup.Replace('#4F6380','#B7C8DF')
        $vigiaMarkup=$vigiaMarkup.Replace('#1356B1','#9DC4FF')
        $vigiaMarkup=$vigiaMarkup.Replace('#435977','#C5D8F4')
        $vigiaMarkup=$vigiaMarkup.Replace('#007F9E','#36C5F0')
        $vigiaMarkup=$vigiaMarkup.Replace('Background="White"','Background="#182332"').Replace('Property="Background" Value="White"','Property="Background" Value="#182332"')
    }
    [xml]$vigiaXaml=$vigiaMarkup
$janelaWatchBits=[Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $vigiaXaml))
$janelaWatchBits.Height=[Math]::Min($janelaWatchBits.Height,[Windows.SystemParameters]::WorkArea.Height-18)
$uiWatchBits=@{}
foreach($nome in 'Cpu','Resumo','Recado','Fabricante','Testar','Voltar','Core','Cfg','Jogo','Graficos','Present','Atualizar','Comparar','Metricas','RevisarCpu','Sessao','Monitores','Capturas','Energia'){
    $uiWatchBits[$nome]=$janelaWatchBits.FindName($nome)
}

if($env:WATCHBITS_GAMER_ORIGEM -eq 'PainelIntegrado'){
    foreach($id in 'Grupo0','Grupo1','Grupo2'){$janelaWatchBits.FindName($id).Visibility='Collapsed'}
    $janelaWatchBits.FindName('TituloGamer').Text='VBS  ·  HVCI'
    $janelaWatchBits.Title='WatchBits  ·  VBS  ·  HVCI'
    $janelaWatchBits.MinHeight=340
    $janelaWatchBits.Height=[Math]::Min(420,[Windows.SystemParameters]::WorkArea.Height-18)
}
function Show-WatchBitsMensagem([string]$Texto) {
    [void][Windows.MessageBox]::Show($janelaWatchBits,$Texto,'Windows Gamer','OK','Information')
}
function Update-WatchBitsTela {
    $uiWatchBits.Testar.IsEnabled=$false
    $uiWatchBits.Voltar.IsEnabled=$false
    try {
        $script:vigiaLeitura=Get-WatchBitsEstado
        $v=$script:vigiaLeitura
        $acesso=if($v.Administrador){(Get-WatchBitsTexto 'Administrador' 'Administrator')}else{(Get-WatchBitsTexto 'Usuário' 'User')}
        $uiWatchBits.Cpu.Text=$v.CPU+'   ·   '+$acesso
        $estado=@((Get-WatchBitsTexto 'desativado' 'off'),(Get-WatchBitsTexto 'configurado e parado' 'configured but stopped'),(Get-WatchBitsTexto 'em execução' 'running'))[$v.VBS]
        $hv=if($v.HVCI){(Get-WatchBitsTexto 'ativa' 'on')}else{(Get-WatchBitsTexto 'inativa' 'off')}
        $uiWatchBits.Resumo.Text=if($script:WatchBitsEN){"VBS $estado    ·    Memory integrity $hv"}else{"VBS $estado    ·    Integridade da memória $hv"}
        $uiWatchBits.Fabricante.Text=$v.Fabricante+(Get-WatchBitsTexto '   ·   O teste de VBS preserva as mitigações da CPU e o CFG.' '   ·   The VBS test preserves CPU mitigations and CFG.')
        if($env:WATCHBITS_GAMER_ORIGEM -eq 'WatchBits' -and $env:WATCHBITS_GAMER_CPU){
            $uiWatchBits.Fabricante.Text=$v.Fabricante+'   /   '+$env:WATCHBITS_GAMER_CPU
        }
        $aviso=(Get-WatchBitsTexto 'O teste salva as duas preferências locais antes de solicitar a desativação. Reinicie o PC e reabra este painel para verificar o resultado.' 'The test saves both local preferences before requesting a change. Restart the PC and reopen this panel to check the result.')
        if($null -ne $v.Copia){
            $anterior=Get-WatchBitsOriginal $v.Copia
            $aviso=if($v.Inicializacao -eq $anterior.Boot){(Get-WatchBitsTexto 'Cópia salva. Reinicie o Windows para conferir o efeito das preferências.' 'Backup saved. Restart Windows to check the effect of the settings.')}
                elseif($v.VBS -eq 0 -and -not $v.HVCI){(Get-WatchBitsTexto 'O Windows confirmou que VBS e HVCI estão desativados. A cópia anterior está disponível para restauração.' 'Windows confirmed that VBS and HVCI are off. The previous settings can be restored.')}
                else{(Get-WatchBitsTexto 'O Windows ainda informa VBS configurado ou ativo, ou HVCI em execução. O teste não confirmou a desativação completa.' 'Windows still reports that VBS is configured or running, or that HVCI is running. The test could not confirm that both were disabled.')}
        } elseif($v.VBS -ne 2) { $aviso=(Get-WatchBitsTexto 'O VBS já está fora de execução. Não há teste pendente neste computador.' 'VBS is already stopped. There is no pending test on this PC.') }

        if($v.Restricao){$aviso+=(Get-WatchBitsTexto ' Ajuste indisponível. ' ' Change unavailable. ')+$v.Restricao}
        elseif(-not $v.Administrador){$aviso+=(Get-WatchBitsTexto ' Para alterar, abra o WatchBits como administrador.' ' To change settings, run WatchBits as administrator.')}
        else {
            $uiWatchBits.Testar.IsEnabled=($v.VBS -eq 2 -and $null -eq $v.Copia)
            $uiWatchBits.Voltar.IsEnabled=($null -ne $v.Copia)
        }
        $uiWatchBits.Recado.Text=$aviso
    } catch {
        $uiWatchBits.Resumo.Text=(Get-WatchBitsTexto 'Leitura indisponível' 'Status unavailable')
        $uiWatchBits.Recado.Text=$_.Exception.Message
    }
}
function Confirm-WatchBitsPerfil([bool]$Restaurar) {
    $mensagem=if($Restaurar){(Get-WatchBitsTexto 'Recuperar os valores anteriores de VBS e integridade da memória e encerrar o teste?' 'Restore the previous VBS and memory integrity settings and end the test?')}
    else{(Get-WatchBitsTexto 'Salvar a configuração atual e solicitar que o Windows desative o VBS e a integridade da memória? Isso reduz a proteção do kernel e pode impedir a abertura de jogos com anticheat. O ajuste permanece até a restauração ou até o Windows mudar a configuração.' 'Save current settings and ask Windows to disable VBS and memory integrity? This reduces kernel protection and may stop games with anti-cheat software from launching. The settings remain in effect until they are restored or Windows changes them.')}
    $mensagem+=(Get-WatchBitsTexto ' Reinicie manualmente para aplicar a mudança.' ' Restart manually for the change to take effect.')
    if([Windows.MessageBox]::Show($janelaWatchBits,$mensagem,(Get-WatchBitsTexto 'Confirmar ajuste' 'Confirm change'),'YesNo','Warning','No') -ne 'Yes'){return}
    try {
        Invoke-WatchBitsMudanca $script:vigiaLeitura $Restaurar
        Show-WatchBitsMensagem (Get-WatchBitsTexto 'Preferências verificadas. Reinicie o computador e confira o estado real no painel.' 'Settings verified. Restart the computer and check the actual status in the dashboard.')
    } catch { Show-WatchBitsMensagem $_.Exception.Message }
    Update-WatchBitsTela
}

function Select-WatchBitsCsv([string]$Titulo) {
    $escolha=New-Object Microsoft.Win32.OpenFileDialog
    $escolha.Filter=(Get-WatchBitsTexto 'Capturas do PresentMon (*.csv)|*.csv' 'PresentMon captures (*.csv)|*.csv')
    $escolha.Title=$Titulo
    $escolha.Multiselect=$true
    if($escolha.ShowDialog($janelaWatchBits)) { return $escolha.FileNames }
}
function Open-WatchBitsAlvo([string]$Alvo){
    try { Start-Process -FilePath $Alvo } catch { Show-WatchBitsMensagem $_.Exception.Message }
}
$script:abrirCpuWatchBits=$false
if($env:WATCHBITS_GAMER_ORIGEM -eq 'WatchBits'){
    $uiWatchBits.RevisarCpu.Visibility='Visible'
    $uiWatchBits.RevisarCpu.Add_Click({$script:abrirCpuWatchBits=$true; $janelaWatchBits.Close()})
    $itensSessao=@($env:WATCHBITS_GAMER_ENERGIA,$env:WATCHBITS_GAMER_TELAS | Where-Object {$_})
    if($itensSessao.Count){
        $uiWatchBits.Sessao.Text=(Get-WatchBitsTexto 'Ao abrir   ·   ' 'At launch   ·   ')+($itensSessao -join '     /     ')
        $uiWatchBits.Sessao.Visibility='Visible'
    }
}
$uiWatchBits.Monitores.Add_Click({Open-WatchBitsAlvo 'ms-settings:display-advanced'})
$uiWatchBits.Capturas.Add_Click({Open-WatchBitsAlvo 'ms-settings:gaming-gamedvr'})
$uiWatchBits.Energia.Add_Click({Open-WatchBitsAlvo (Join-Path ([Environment]::SystemDirectory) 'powercfg.cpl')})
$uiWatchBits.Testar.Add_Click({Confirm-WatchBitsPerfil $false})
$uiWatchBits.Voltar.Add_Click({Confirm-WatchBitsPerfil $true})
$uiWatchBits.Atualizar.Add_Click({Update-WatchBitsTela})
$uiWatchBits.Core.Add_Click({Open-WatchBitsAlvo 'windowsdefender://coreisolation'})
$uiWatchBits.Cfg.Add_Click({Open-WatchBitsAlvo 'windowsdefender://exploitprotection'})
$uiWatchBits.Jogo.Add_Click({Open-WatchBitsAlvo 'ms-settings:gaming-gamemode'})
$uiWatchBits.Graficos.Add_Click({Open-WatchBitsAlvo 'ms-settings:display-advancedgraphics'})
$uiWatchBits.Present.Add_Click({Open-WatchBitsAlvo 'https://github.com/GameTechDev/PresentMon/releases'})
$uiWatchBits.Comparar.Add_Click({
    try {
        $baseCsv=@(Select-WatchBitsCsv (Get-WatchBitsTexto 'ANTES  ·  Selecione as capturas de referência' 'BEFORE  ·  Select the baseline captures'))
        if(-not $baseCsv.Count){return}
        $testeCsv=@(Select-WatchBitsCsv (Get-WatchBitsTexto 'DEPOIS  ·  Selecione as capturas do teste' 'AFTER  ·  Select the test captures'))
        if(-not $testeCsv.Count){return}
        $janelaWatchBits.Cursor=[Windows.Input.Cursors]::Wait
        $uiWatchBits.Metricas.Visibility='Collapsed'
        $m=Compare-WatchBitsCapturas $baseCsv $testeCsv
        $uiWatchBits.Metricas.Text=((Get-WatchBitsTexto '{0}   ·   {1} capturas por grupo' '{0}   ·   {1} captures per group') -f $m.Jogo,$m.CapturasPorGrupo)+[Environment]::NewLine+
            ((Get-WatchBitsTexto 'FPS médio   {0} → {1}  ({2}%)      P99   {3} → {4} ms  ({5}%)' 'Average FPS   {0} → {1}  ({2}%)      P99   {3} → {4} ms  ({5}%)') -f $m.FpsAntes,$m.FpsDepois,$m.FpsVariacaoPct,$m.P99AntesMs,$m.P99DepoisMs,$m.P99VariacaoPct)+[Environment]::NewLine+$m.Resultado
        $uiWatchBits.Metricas.Visibility='Visible'
        $uiWatchBits.Metricas.BringIntoView()
    } catch { Show-WatchBitsMensagem $_.Exception.Message }
    finally { $janelaWatchBits.Cursor=$null }
})
Update-WatchBitsTela
[void]$janelaWatchBits.ShowDialog()
if($script:abrirCpuWatchBits){exit 24}
