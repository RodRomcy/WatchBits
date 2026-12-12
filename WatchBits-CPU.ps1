#Requires -Version 5.1
# Cópia integrada ao WatchBits. Use -Painel para abrir a interface gráfica.
<#
.SYNOPSIS
    Gerenciador de Mitigacoes de Execucao Especulativa para Windows 10 e Windows 11.

.DESCRIPTION
    Substituto moderno do "Manage Speculative Execution Protection Settings v3.3" (2020).
    Baseado exclusivamente na documentacao oficial da Microsoft:

      KB4073119 - Windows client guidance to protect against silicon-based microarchitectural
                  and speculative execution side-channel vulnerabilities
                  (ultima atualizacao: 09/04/2024 - inclui CVE-2022-0001 / BHI)

      KB4074629 - Understanding Get-SpeculationControlSettings PowerShell script output

    Diferencas em relacao ao script de 2020:
      - Inclui os bits novos: BHI (2024), AMD Branch Type Confusion (2022) e AMD Inception (2023).
      - Compara o estado atual com o PADRAO do Windows, em vez de adivinhar.
      - Compara o que esta CONFIGURADO no registro com o que esta EM VIGOR no kernel
        (quando o modulo oficial SpeculationControl esta disponivel).
      - Backups ficam em %ProgramData%\MitigacoesEspeculativas\Backup, pasta acessivel
        apenas a Administradores e SYSTEM. Na restauracao, cada arquivo e validado
        (dono e conteudo) e os valores sao gravados um a um; nada e importado as cegas.
      - O perfil "padrao" APAGA as chaves de sobrescrita em vez de gravar 0.
      - Perfis podem ser combinados: -Perfil intel-bhi,ssbd
      - Suporta -WhatIf e -Confirm nativos do PowerShell.
      - Devolve codigo de saida (0 ok, 1 erro, 2 cancelado, 3 delegado a janela elevada).
      - Nunca reinicia o computador sozinho. Nunca. A decisao e sua.
      - Funciona sem administrador nos modos Status e Relatorio.

.USO
    Rodar SEM parametros abre o menu interativo, que e o caminho normal
    para uso humano. Os parametros continuam valendo para quem automatiza
    ou chama este script de outro script:

    .\Mitigacoes_Execucao_Especulativa.ps1                         # MENU INTERATIVO
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Status             # estado (somente leitura)
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Status -Verificar  # + verificacao oficial
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Backup             # salva o estado atual
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Definir -Perfil padrao
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Definir -Perfil amd-btc,amd-inception,ssbd
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Restaurar [-Backup ultimo | -Backup 20261019_143000]
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Remover
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Relatorio
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao InstalarModulo
    .\Mitigacoes_Execucao_Especulativa.ps1 -Acao Ajuda

    -WhatIf     mostra o que seria feito, sem alterar nada (nem pede administrador).
    -Confirm    pede confirmacao no padrao do PowerShell.
    -Sim        nenhuma pergunta (equivale a -Confirm:$false). Com -Sim, a janela
                elevada roda, fecha sozinha e o codigo de saida dela e devolvido.
#>

[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'Medium')]
param(
    [ValidateSet('Status','Backup','Restaurar','Remover','Definir','Relatorio','InstalarModulo','Ajuda')]
    [string]$Acao = 'Status',

    # Um ou mais perfis. Aceita "-Perfil a,b" ou "-Perfil 'a,b'".
    [string[]]$Perfil = @(),

    # Backup a restaurar sem perguntar: carimbo (yyyyMMdd_HHmmss) ou "ultimo".
    [ValidatePattern('^(\d{8}_\d{6}|ultimo)$')]
    [string]$Backup = '',

    # Nenhuma pergunta. Mantido por compatibilidade; equivale a -Confirm:$false.
    [switch]$Sim,

    # Roda Get-SpeculationControlSettings (modulo oficial da Microsoft).
    # So tem efeito junto com -Acao Status.
    [switch]$Verificar,
    [switch]$Painel
)

$ErrorActionPreference = 'Continue'
$script:Cmdlet       = $PSCmdlet
$script:CodigoSaida  = 0      # 0 ok, 1 erro, 2 cancelado, 3 delegado a janela elevada
$script:EhAdmin      = $null
$script:LogPronto    = $false
$script:CacheOficial = $null
$script:MotivoSemOficial = ''
$script:ConfirmExplicito = $null
if ($PSBoundParameters.Keys -contains 'Confirm') { $script:ConfirmExplicito = [bool]$PSBoundParameters['Confirm'] }

# Com -WhatIf, o autoload do CimCmdlets imprimiria "What if: Set Alias" para cada
# alias do modulo. Carregamos antes, com WhatIf desligado.
if ($WhatIfPreference) {
    $WhatIfPreference = $false
    Import-Module CimCmdlets -ErrorAction SilentlyContinue
    $WhatIfPreference = $true
}

$PastaScript = $PSScriptRoot
if (-not $PastaScript) { $PastaScript = (Get-Location).Path }

# Backups em pasta protegida: so Administradores e SYSTEM leem/gravam. Antes ficavam
# ao lado do script, onde qualquer processo do usuario podia plantar um .reg que a
# janela elevada importaria em HKLM.
$PastaDados        = Join-Path $env:ProgramData 'MitigacoesEspeculativas'
$PastaBackup       = Join-Path $PastaDados 'Backup'
$PastaBackupAntiga = Join-Path $PastaScript 'Backup_Registro'
$PastaRelatorio    = Join-Path $PastaScript 'Relatorios'

$baseLog = $env:LOCALAPPDATA
if (-not $baseLog) { $baseLog = $env:TEMP }
$PastaLog   = Join-Path $baseLog 'MitigacoesEspeculativas'
$ArquivoLog = Join-Path $PastaLog 'Mitigacoes.log'

$MaxBackups  = 20
$MaxLogBytes = 1MB

$ChaveMM   = 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management'
$ChaveVirt = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Virtualization'
$RegMM     = 'HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management'
$RegVirt   = 'HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Virtualization'

$FonteKB = 'KB4073119 (09/04/2024)'

# Constrained Language Mode (WDAC/AppLocker/Smart App Control): varias chamadas .NET
# sao bloqueadas e o modulo oficial (que usa Add-Type) nao carrega.
$ModoRestrito = $ExecutionContext.SessionState.LanguageMode -ne 'FullLanguage'

# ----------------------------------------------------------------------------
# Perfis oficiais. Cada valor vem literal do KB4073119.
# O Mask e sempre 3, conforme a propria Microsoft ("A value of 3 is accurate
# for FeatureSettingsOverrideMask for both the enable and disable settings").
# Aplica = fabricantes para os quais o KB documenta o valor.
# ----------------------------------------------------------------------------
$Perfis = [ordered]@{
    'padrao'           = @{ Valor = 0;        Apagar = $true; Nome = 'Padrao do Windows sem sobrescritas'; Seguranca = 'Padrao';   Aplica = @('Intel','AMD','ARM') }
    'desligar-v2'      = @{ Valor = 1;        Nome = 'Desligar mitigacao do Spectre v2 (CVE-2017-5715)';       Seguranca = 'REDUZIDA'; Aplica = @('Intel','AMD') }
    'ssbd'             = @{ Valor = 8;        Nome = 'SSBD (CVE-2018-3639) + Spectre v2 + Meltdown';           Seguranca = 'MAIOR';    Aplica = @('Intel','AMD') }
    'amd-arm-v2'       = @{ Valor = 64;       Nome = 'AMD e ARM: Spectre v2 usuario->kernel';                 Seguranca = 'MAIOR';    Aplica = @('AMD','ARM') }
    'amd-completo'     = @{ Valor = 72;       Nome = 'AMD: Spectre v2 usuario->kernel + SSBD';                Seguranca = 'MAIOR';    Aplica = @('AMD');   MinVm = $true }
    'intel-full'       = @{ Valor = 72;       Nome = 'TAA + MDS + L1TF + SSBD, mantendo Hyper-Threading';      Seguranca = 'MAIOR';    Aplica = @('Intel'); MinVm = $true }
    'intel-full-semht' = @{ Valor = 8264;     Nome = 'TAA + MDS + L1TF + SSBD, com Hyper-Threading DESLIGADO'; Seguranca = 'MAIOR';    Aplica = @('Intel'); MinVm = $true }
    'intel-bhi'        = @{ Valor = 8388608;  Nome = 'Branch History Injection (CVE-2022-0001)';              Seguranca = 'MAIOR';    Aplica = @('Intel') }
    'intel-completo'   = @{ Valor = 8396872;  Nome = 'TAA + MDS + L1TF + SSBD + HT off + BHI';                 Seguranca = 'MAIOR';    Aplica = @('Intel'); MinVm = $true }
    'amd-btc'          = @{ Valor = 16777280; Nome = 'Branch Type Confusion (CVE-2022-23825)';                 Seguranca = 'MAIOR';    Aplica = @('AMD') }
    'amd-inception'    = @{ Valor = 67108928; Nome = 'Return Address Predictor / Inception (CVE-2023-20569)';  Seguranca = 'MAIOR';    Aplica = @('AMD') }
    'desligar-tudo'    = @{ Valor = 3;        Nome = 'DESATIVAR Spectre v2, Meltdown, MDS, TAA, SSBD e L1TF';  Seguranca = 'REDUZIDA'; Aplica = @('Intel','AMD') }
}

# Bits conhecidos, para decodificar qualquer valor encontrado no registro.
$Bits = @(
    @{ Hex = 0x00000001; Nome = 'Spectre v2 desligado';        Detalhe = 'CVE-2017-5715 - desativa a mitigacao' }
    @{ Hex = 0x00000002; Nome = 'Meltdown desligado';          Detalhe = 'CVE-2017-5754 - desativa a mitigacao' }
    @{ Hex = 0x00000008; Nome = 'SSBD ativo';                  Detalhe = 'CVE-2018-3639 - Speculative Store Bypass' }
    @{ Hex = 0x00000040; Nome = 'Spectre v2 usuario->kernel';  Detalhe = 'AMD/ARM; em Intel, junto com 0x8, e o valor 72 do KB (MDS/TAA/L1TF)' }
    @{ Hex = 0x00002000; Nome = 'Hyper-Threading desligado';   Detalhe = 'parte do valor 8264 do KB (MDS/L1TF sem HT)' }
    @{ Hex = 0x00800000; Nome = 'BHI ativo';                   Detalhe = 'CVE-2022-0001 - Branch History Injection (Intel)' }
    @{ Hex = 0x01000000; Nome = 'AMD BTC ativo';               Detalhe = 'CVE-2022-23825 - Branch Type Confusion' }
    @{ Hex = 0x04000000; Nome = 'AMD Inception ativo';         Detalhe = 'CVE-2023-20569 - Return Address Predictor' }
)

# Padroes do Windows, num unico lugar (Status e Relatorio usam esta tabela).
$PadroesWindows = @(
    @{ Item = 'Spectre v2 (CVE-2017-5715)'; Padrao = 'ATIVO por padrao' }
    @{ Item = 'Meltdown (CVE-2017-5754)';   Padrao = 'ATIVO por padrao' }
    @{ Item = 'Spectre v1 (CVE-2017-5753)'; Padrao = 'ATIVO, sem opcao de desligar' }
    @{ Item = 'SSBD (CVE-2018-3639)';       Padrao = 'DESLIGADO por padrao (Intel/AMD)' }
    @{ Item = 'MDS / TAA / MMIO';           Padrao = 'ATIVOS por padrao' }
    @{ Item = 'BHI (CVE-2022-0001)';        Padrao = 'DESLIGADO por padrao (opt-in)' }
)

# ----------------------------------------------------------------------------
# Utilitarios
# ----------------------------------------------------------------------------
function Escrever-Linha {
    param([string]$Texto = '', [string]$Cor = '')
    if ($Painel) { [void]$script:HistoricoCpu.AppendLine($Texto) }
    elseif ($Cor) { Write-Host $Texto -ForegroundColor $Cor } else { Write-Host $Texto }
    if ($WhatIfPreference -or ($Painel -and $script:SomenteConsulta)) { return }
    # O log e melhor esforco: se a pasta nao for gravavel, o script continua.
    # Gira ao passar de $MaxLogBytes (guarda uma geracao anterior em .1).
    try {
        if (-not $script:LogPronto) {
            $script:LogPronto = $true
            if (-not (Test-Path -LiteralPath $PastaLog)) {
                New-Item -ItemType Directory -Path $PastaLog -Force -WhatIf:$false -ErrorAction Stop | Out-Null
            }
            $info = Get-Item -LiteralPath $ArquivoLog -ErrorAction SilentlyContinue
            if ($info -and $info.Length -gt $MaxLogBytes) {
                Move-Item -LiteralPath $ArquivoLog -Destination ($ArquivoLog + '.1') -Force -WhatIf:$false -ErrorAction Stop
            }
        }
        Add-Content -Path $ArquivoLog -Value ("{0}  {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Texto) -Encoding UTF8 -WhatIf:$false -ErrorAction Stop
    } catch { }
}

function Nova-Linha {
    param([string]$Texto = '', [string]$Cor = 'White')
    @{ Texto = $Texto; Cor = $Cor }
}

function Mostrar-Linhas {
    param($Linhas)
    foreach ($l in @($Linhas)) { Escrever-Linha $l.Texto $l.Cor }
}

function Testar-Administrador {
    if ($null -ne $script:EhAdmin) { return $script:EhAdmin }
    $r = $false
    try {
        $identidade = [Security.Principal.WindowsIdentity]::GetCurrent()
        $papel = New-Object Security.Principal.WindowsPrincipal($identidade) -ErrorAction Stop
        $r = $papel.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    } catch {
        # Constrained Language Mode bloqueia as chamadas acima. "whoami /groups" funciona
        # em qualquer modo e o SID de nivel de integridade Alto/Sistema nao depende de idioma.
        try { $r = [bool]((whoami /groups) -match 'S-1-16-(12288|16384)') } catch { $r = $false }
    }
    $script:EhAdmin = $r
    return $r
}

function Confirmar {
    param([string]$Mensagem)
    # -WhatIf: ninguem e perguntado; o ShouldProcess logo depois apenas descreve a acao.
    if ($Painel) { return (Confirmar-PainelCpu $Mensagem) }
    if ($Sim -or $WhatIfPreference) { return $true }
    # -Confirm:$false = sem perguntas; -Confirm = o proprio ShouldProcess pergunta.
    if ($null -ne $script:ConfirmExplicito) { return $true }
    $resposta = Read-Host "$Mensagem [S/N]"
    return ($resposta -match '^(s|sim|y|yes)$')
}

function Pode-Alterar {
    param([string]$Alvo, [string]$Operacao)
    # O ShouldProcess so enxerga o -WhatIf passado ao script. Se $WhatIfPreference
    # estiver ligado por outro caminho (sessao, script chamador), tambem e simulacao:
    # nunca gravar nesse caso.
    try {
        $permitido = $script:Cmdlet.ShouldProcess($Alvo, $Operacao)
        if ($permitido -and $WhatIfPreference) {
            Write-Host ('What if: "{0}" em "{1}".' -f $Operacao, $Alvo)
            return $false
        }
        return $permitido
    }
    catch {
        # Modo restrito bloqueia chamar metodos de $PSCmdlet; reproduzimos o essencial.
        if ($WhatIfPreference) {
            Write-Host ('What if: "{0}" em "{1}".' -f $Operacao, $Alvo)
            return $false
        }
        if ($script:ConfirmExplicito -eq $true) {
            return ((Read-Host ("{0} em {1}. Confirma? [S/N]" -f $Operacao, $Alvo)) -match '^(s|sim|y|yes)$')
        }
        return $true
    }
}

function Marcar-NaoAlterado {
    # ShouldProcess negou: em -WhatIf isso e sucesso (simulacao); senao, cancelamento.
    if ($WhatIfPreference) { $script:CodigoSaida = 0 } else { $script:CodigoSaida = 2 }
}

function Caminho-Reg {
    param([string]$CaminhoPS)
    return $CaminhoPS.Replace('HKLM:\', 'HKLM\')
}

function Iniciar-Elevado {
    param([string[]]$ArgumentosExtras = @())

    if ($Painel) { throw 'Abra o WatchBits como administrador e selecione novamente a ação.' }
    # Reabre ESTE script numa sessao elevada.
    #   - Interativo: "-NoExit" mantem a janela aberta para voce ver o resultado.
    #   - Com -Sim (automacao): espera a janela terminar e devolve o codigo de saida dela.
    #   - Nao forcamos "-ExecutionPolicy Bypass"; repassamos a politica desta sessao.
    $politica = Get-ExecutionPolicy -Scope Process
    if ($politica -eq 'Undefined') { $politica = Get-ExecutionPolicy }

    # Start-Process junta a lista com espacos sem quotar; o caminho vai entre aspas.
    $caminho = "`"$PSCommandPath`""
    $lista = @('-NoProfile')
    if (-not $Sim) { $lista += '-NoExit' }
    if ($politica -and "$politica" -ne 'Undefined') { $lista += @('-ExecutionPolicy', "$politica") }
    $lista += @('-File', $caminho)
    $lista += @($ArgumentosExtras)
    if ($Sim) { $lista += '-Sim' }

    # Start-Process nao tem -WhatIf (nao usa ShouldProcess); em -WhatIf o script nem
    # chega aqui, porque as acoes so descrevem e nao elevam.
    try {
        if ($Sim) {
            $proc = Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $lista -Wait -PassThru -ErrorAction Stop
            $script:CodigoSaida = $proc.ExitCode
            Escrever-Linha ("  A janela elevada terminou com codigo {0}." -f $proc.ExitCode) DarkGray
        } else {
            Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $lista -ErrorAction Stop
            $script:CodigoSaida = 3
            Escrever-Linha '  O resultado aparece na janela elevada.' DarkGray
        }
    } catch {
        $script:CodigoSaida = 1
        Escrever-Linha '  Nao foi possivel abrir a janela elevada (UAC cancelado?).' Red
        Escrever-Linha ("  Detalhe: {0}" -f $_.Exception.Message) DarkGray
    }
}

function ConverterPara-UInt32 {
    # REG_DWORD com o bit alto ligado chega como Int32 negativo; [uint32] direto lancaria.
    param($Valor)
    if ($null -eq $Valor) { return $null }
    try { return [uint32]([int64]$Valor -band 4294967295) } catch { return $null }
}

function Obter-ValorDword {
    param([string]$Caminho, [string]$Nome)
    try {
        $item = Get-ItemProperty -Path $Caminho -Name $Nome -ErrorAction Stop
        return (ConverterPara-UInt32 $item.$Nome)
    } catch { return $null }
}

function Obter-ValorTexto {
    param([string]$Caminho, [string]$Nome)
    try { return [string](Get-ItemProperty -Path $Caminho -Name $Nome -ErrorAction Stop).$Nome } catch { return $null }
}

# ----------------------------------------------------------------------------
# Pasta protegida (backups)
# ----------------------------------------------------------------------------
function Testar-DonoConfiavel {
    # Dono = Administradores (BA) ou SYSTEM (SY). Um usuario comum nao consegue
    # atribuir esses donos a um arquivo ou pasta que ele mesmo criou.
    param([string]$Sddl)
    return ($Sddl -match '^O:(BA|SY)')
}

function Testar-SddlProtegido {
    # Pasta aceita somente se: dono BA/SY, DACL protegida (sem heranca) e todas as
    # entradas de permissao concedidas apenas a SY ou BA.
    param([string]$Sddl)
    if (-not (Testar-DonoConfiavel $Sddl)) { return $false }
    if ($Sddl -notmatch 'D:([A-Z]*)(\(.*)$') { return $false }
    $flags = $Matches[1]
    $aces  = $Matches[2]
    if ($flags -notmatch 'P') { return $false }
    $aces = ($aces -split 'S:')[0]
    $encontradas = 0
    $aces = $aces.Trim()
    if (-not ($aces.StartsWith('(') -and $aces.EndsWith(')'))) { return $false }
    foreach ($ace in ($aces.Substring(1, $aces.Length - 2) -split '\)\(')) {
        $campos = $ace -split ';'
        if ($campos.Count -lt 6) { return $false }
        if ($campos[0] -eq 'A' -and $campos[5] -notin @('SY','BA')) { return $false }
        $encontradas++
    }
    return ($encontradas -gt 0)
}

function Testar-Reparse {
    param($Item)
    return ("$($Item.Attributes)" -match 'ReparsePoint')
}

function Garantir-PastaProtegida {
    if (-not (Testar-Administrador)) { return $false }
    foreach ($pasta in @($PastaDados, $PastaBackup)) {
        if (Test-Path -LiteralPath $pasta) {
            $item = Get-Item -LiteralPath $pasta -Force -ErrorAction SilentlyContinue
            $sddl = ''
            try { $sddl = (Get-Acl -LiteralPath $pasta -ErrorAction Stop).Sddl } catch { }
            # Pasta (ou link/junction) criada por outra conta: pode ter sido plantada.
            # Nao mexemos no que ela aponta; apenas a tiramos do caminho.
            if (-not $item -or -not $item.PSIsContainer -or (Testar-Reparse $item) -or -not (Testar-DonoConfiavel $sddl)) {
                $novoNome = '{0}.suspeito_{1}' -f (Split-Path $pasta -Leaf), (Get-Date -Format 'yyyyMMdd_HHmmss')
                Escrever-Linha ("  AVISO: {0} nao pertence a Administradores/SYSTEM. Renomeando para {1}." -f $pasta, $novoNome) Yellow
                try { Rename-Item -LiteralPath $pasta -NewName $novoNome -WhatIf:$false -ErrorAction Stop }
                catch {
                    Escrever-Linha ("  ERRO: nao foi possivel renomear: {0}" -f $_.Exception.Message) Red
                    return $false
                }
            }
        }
        if (-not (Test-Path -LiteralPath $pasta)) {
            # Sem -Force: se alguem criar a pasta entre o teste e aqui, falhamos em vez
            # de aplicar ACL numa pasta (ou junction) alheia.
            try { New-Item -ItemType Directory -Path $pasta -WhatIf:$false -ErrorAction Stop | Out-Null }
            catch {
                Escrever-Linha ("  ERRO: nao foi possivel criar {0}: {1}" -f $pasta, $_.Exception.Message) Red
                return $false
            }
        }
        $item = Get-Item -LiteralPath $pasta -Force
        if (Testar-Reparse $item) { Escrever-Linha ("  ERRO: {0} virou um link. Abortado." -f $pasta) Red; return $false }

        # /reset descarta permissoes explicitas que alguem tenha acrescentado (senao a
        # verificacao abaixo falharia para sempre); /inheritance:r corta a heranca do
        # ProgramData (que deixa Usuarios criarem arquivos); /grant:r deixa so SY e BA.
        & icacls $pasta /setowner '*S-1-5-32-544' /Q 2>&1 | Out-Null
        & icacls $pasta /reset /Q 2>&1 | Out-Null
        & icacls $pasta /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' /Q 2>&1 | Out-Null
        $sddl = ''
        try { $sddl = (Get-Acl -LiteralPath $pasta -ErrorAction Stop).Sddl } catch { }
        if (-not (Testar-SddlProtegido $sddl)) {
            Escrever-Linha ("  ERRO: nao foi possivel restringir as permissoes de {0}." -f $pasta) Red
            return $false
        }
    }
    return $true
}

# ----------------------------------------------------------------------------
# Coleta de informacoes
# ----------------------------------------------------------------------------
function Obter-Sistema {
    $cv  = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -ErrorAction SilentlyContinue
    $cpu = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1

    # O registro mantem ProductName desatualizado em varias maquinas (ex.: Windows 11
    # que ainda reporta "Windows 10 Pro"). A classificacao usa o build: >= 22000 = Windows 11.
    $build = [int]$cv.CurrentBuildNumber
    if ($build -ge 22000) { $familia = 'Windows 11' } else { $familia = 'Windows 10' }
    $nomeProduto = '{0} {1}' -f $familia, $cv.EditionID
    $divergencia = ''
    if ($cv.ProductName -and $cv.ProductName -notlike "*$familia*") { $divergencia = $cv.ProductName }

    # DisplayVersion so existe a partir do 20H2; antes disso, ReleaseId (1607 ... 2004).
    $versao = $cv.DisplayVersion
    if (-not $versao) { $versao = $cv.ReleaseId }

    # Fabricante pelo campo certo (GenuineIntel / AuthenticAMD) e arquitetura pelo
    # codigo do WMI (5 = ARM, 12 = ARM64), em vez de procurar texto no nome.
    $fabricante = 'Desconhecido'
    if ($cpu) {
        if ($cpu.Architecture -in @(5, 12))            { $fabricante = 'ARM' }
        elseif ($cpu.Manufacturer -eq 'GenuineIntel')  { $fabricante = 'Intel' }
        elseif ($cpu.Manufacturer -eq 'AuthenticAMD')  { $fabricante = 'AMD' }
        elseif ($cpu.Name -match 'Intel')              { $fabricante = 'Intel' }
        elseif ($cpu.Name -match 'AMD')                { $fabricante = 'AMD' }
    }

    # "Update Revision" tem 8 bytes. Conforme o fabricante a revisao fica na metade
    # baixa ou alta; usamos a que nao for zero. Calculo manual (sem BitConverter)
    # para funcionar tambem em modo restrito.
    $micro = $null
    try {
        $b = (Get-ItemProperty 'HKLM:\HARDWARE\DESCRIPTION\System\CentralProcessor\0' -Name 'Update Revision' -ErrorAction Stop).'Update Revision'
        if ($b -and $b.Count -ge 4) {
            $baixo = [uint32]([int64]$b[0] + [int64]$b[1] * 256 + [int64]$b[2] * 65536 + [int64]$b[3] * 16777216)
            $alto  = [uint32]0
            if ($b.Count -ge 8) { $alto = [uint32]([int64]$b[4] + [int64]$b[5] * 256 + [int64]$b[6] * 65536 + [int64]$b[7] * 16777216) }
            $rev = $baixo
            if ($baixo -eq 0 -and $alto -ne 0) { $rev = $alto }
            $micro = '0x{0:X8}' -f $rev
        }
    } catch { }

    $vbs = 'Indisponivel'
    try {
        $dg = Get-CimInstance -ClassName Win32_DeviceGuard -Namespace 'root\Microsoft\Windows\DeviceGuard' -ErrorAction Stop
        if ($dg.VirtualizationBasedSecurityStatus -eq 2) {
            # SecurityServicesRunning: 1 = Credential Guard, 2 = HVCI
            $servicos = @()
            if ($dg.SecurityServicesRunning -contains 1) { $servicos += 'Credential Guard' }
            if ($dg.SecurityServicesRunning -contains 2) { $servicos += 'HVCI' }
            if ($servicos.Count -gt 0) { $vbs = 'Ativo ({0})' -f ($servicos -join ' + ') } else { $vbs = 'Ativo' }
        } elseif ($dg.VirtualizationBasedSecurityStatus -eq 1) { $vbs = 'Preparado' }
        else { $vbs = 'Desativado' }
    } catch { }

    # HypervisorPresent tambem fica verdadeiro so com VBS/Core Isolation. O papel
    # Hyper-V (que hospeda VMs) e identificado pelo servico vmms.
    $hipervisor = (Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue).HypervisorPresent
    $hyperV = [bool](Get-Service -Name vmms -ErrorAction SilentlyContinue)

    @{
        Nome         = $nomeProduto
        Versao       = $versao
        Build        = '{0} (UBR {1})' -f $cv.CurrentBuildNumber, $cv.UBR
        BuildInteiro = $build
        NomeLegado   = $divergencia
        Cpu          = $cpu.Name
        Fabricante   = $fabricante
        Nucleos      = '{0} nucleos / {1} threads' -f $cpu.NumberOfCores, $cpu.NumberOfLogicalProcessors
        Microcodigo  = $micro
        Vbs          = $vbs
        Hipervisor   = [bool]$hipervisor
        HyperV       = $hyperV
    }
}

function Obter-Mitigacoes {
    $override = Obter-ValorDword -Caminho $ChaveMM -Nome 'FeatureSettingsOverride'
    $mask     = Obter-ValorDword -Caminho $ChaveMM -Nome 'FeatureSettingsOverrideMask'
    $legacy   = Obter-ValorDword -Caminho $ChaveMM -Nome 'FeatureSettings'
    $minvm    = Obter-ValorTexto -Caminho $ChaveVirt -Nome 'MinVmVersionForCpuBasedMitigations'

    # Sem Mask (ou com Mask 0) o Windows pode ignorar o Override. Nesse caso nao
    # afirmamos que algo esta desligado.
    $efetivo = ($null -ne $override) -and ($null -ne $mask) -and ($mask -ne 0)
    $aviso = ''
    if ($null -ne $override) {
        if ($null -eq $mask)  { $aviso = 'FeatureSettingsOverrideMask AUSENTE: sem ele o Windows pode ignorar o Override; o estado real tende a ser o padrao.' }
        elseif ($mask -eq 0)  { $aviso = 'FeatureSettingsOverrideMask = 0: o Override provavelmente nao tem efeito; o estado real tende a ser o padrao.' }
        elseif ($mask -ne 3)  { $aviso = ('FeatureSettingsOverrideMask = {0}, diferente do 3 documentado pela Microsoft; o efeito pode nao ser o esperado.' -f $mask) }
    }

    @{
        Override        = $override
        Mask            = $mask
        Legado          = $legacy
        MinVm           = $minvm
        OverrideEfetivo = $efetivo
        AvisoMask       = $aviso
    }
}

function Decodificar-Override {
    param([uint32]$Valor)
    $encontrados = @()
    $conhecidos = 0
    foreach ($bit in $Bits) {
        if (($Valor -band $bit.Hex) -eq $bit.Hex) { $encontrados += $bit }
        $conhecidos = $conhecidos -bor $bit.Hex
    }
    $resto = [int64]$Valor - ([int64]$Valor -band $conhecidos)
    @{ Bits = $encontrados; Desconhecidos = [uint32]$resto }
}

function Linhas-Padroes {
    $l = @(Nova-Linha ("  Padroes do Windows conforme {0}:" -f $FonteKB) DarkGray)
    foreach ($p in $PadroesWindows) {
        $l += Nova-Linha ("    {0} {1}" -f ($p.Item + ' ').PadRight(34, '.'), $p.Padrao) DarkGray
    }
    return $l
}

# ----------------------------------------------------------------------------
# Verificacao oficial (modulo SpeculationControl da Microsoft)
# ----------------------------------------------------------------------------
function Obter-ResultadoOficial {
    # Nunca instala nada; so usa o modulo se ja estiver presente.
    if ($null -ne $script:CacheOficial) { return $script:CacheOficial }
    $script:MotivoSemOficial = ''
    if ($ModoRestrito) {
        $script:MotivoSemOficial = 'PowerShell em modo restrito (Constrained Language): o modulo oficial usa Add-Type e nao carrega.'
        return $null
    }
    if (-not (Get-Module -ListAvailable -Name SpeculationControl -ErrorAction SilentlyContinue)) {
        $script:MotivoSemOficial = 'modulo SpeculationControl nao instalado.'
        return $null
    }
    try { Import-Module SpeculationControl -ErrorAction Stop }
    catch {
        $script:MotivoSemOficial = ('falha ao carregar o modulo: {0}' -f $_.Exception.Message)
        return $null
    }
    # 6>$null descarta o Write-Host interno do modulo.
    try { $saida = @(Get-SpeculationControlSettings 6>$null) }
    catch {
        $script:MotivoSemOficial = ('falha ao executar a verificacao: {0}' -f $_.Exception.Message)
        return $null
    }
    $obj = $saida | Where-Object { $_ -and $_.PSObject.Properties['BTIWindowsSupportEnabled'] } | Select-Object -First 1
    if (-not $obj) {
        $script:MotivoSemOficial = 'o modulo nao devolveu nenhum resultado.'
        return $null
    }
    $script:CacheOficial = $obj
    return $obj
}

function Montar-ResumoOficial {
    param($R)
    $l = @(Nova-Linha '  Resumo da verificacao oficial:' Cyan)

    if ($R.BTIWindowsSupportEnabled -eq $true)           { $l += Nova-Linha '    Spectre v2 (BTI) ............ ATIVO' Green }
    elseif ($R.BTIDisabledBySystemPolicy -eq $true)      { $l += Nova-Linha '    Spectre v2 (BTI) ............ DESATIVADO pela configuracao do registro' Red }
    elseif ($R.BTIDisabledByNoHardwareSupport -eq $true) { $l += Nova-Linha '    Spectre v2 (BTI) ............ DESATIVADO: falta suporte de hardware/microcodigo' Red }
    else                                                 { $l += Nova-Linha '    Spectre v2 (BTI) ............ DESATIVADO' Red }

    if ($R.KVAShadowRequired -eq $false) {
        $l += Nova-Linha '    Meltdown / KVA Shadow ....... nao necessario (processador nao vulneravel)' Green
    } else {
        if ($R.KVAShadowWindowsSupportEnabled -eq $true) { $l += Nova-Linha '    Meltdown / KVA Shadow ....... ATIVO' Green }
        else { $l += Nova-Linha '    Meltdown / KVA Shadow ....... DESATIVADO' Red }
        $l += Nova-Linha ("    KVA Shadow usa PCID ......... {0}" -f $(if ($R.KVAShadowPcidEnabled -eq $true) { 'sim (custo menor)' } else { 'nao' })) DarkGray
    }

    foreach ($par in @(
        @{ Rotulo = 'SSBD (CVE-2018-3639)'; Ativo = 'SSBDWindowsSupportEnabledSystemWide'; Vulneravel = 'SSBDHardwareVulnerable'; Extra = ' (padrao do Windows: desligado)' },
        @{ Rotulo = 'MDS';                  Ativo = 'MDSWindowsSupportEnabled';            Vulneravel = 'MDSHardwareVulnerable';  Extra = '' },
        @{ Rotulo = 'L1TF';                 Ativo = 'L1TFWindowsSupportEnabled';           Vulneravel = 'L1TFHardwareVulnerable'; Extra = '' },
        @{ Rotulo = 'FBClear (MMIO)';       Ativo = 'FBClearWindowsSupportEnabled';        Vulneravel = '';                       Extra = '' }
    )) {
        $rotulo = ($par.Rotulo + ' ').PadRight(29, '.')
        if ($par.Vulneravel -and $R.($par.Vulneravel) -eq $false) {
            $l += Nova-Linha ("    {0} processador nao vulneravel" -f $rotulo) DarkGray
        } elseif ($R.($par.Ativo) -eq $true) {
            $l += Nova-Linha ("    {0} ATIVO" -f $rotulo) DarkGray
        } else {
            $l += Nova-Linha ("    {0} DESLIGADO{1}" -f $rotulo, $par.Extra) DarkGray
        }
    }

    $rotulo = ('BHI (BHB clear) ').PadRight(29, '.')
    if ($R.BhbEnabled -eq $true) { $l += Nova-Linha ("    {0} ATIVO" -f $rotulo) DarkGray }
    elseif ($R.BhbDisabledNoHardwareSupport -eq $true) { $l += Nova-Linha ("    {0} sem suporte de hardware" -f $rotulo) DarkGray }
    else { $l += Nova-Linha ("    {0} DESLIGADO (padrao do Windows: opt-in)" -f $rotulo) DarkGray }

    foreach ($par in @(
        @{ Rotulo = 'Branch Confusion (AMD)'; Campo = 'BranchConfusionStatus' },
        @{ Rotulo = 'GDS (Downfall)';         Campo = 'GdsStatus' },
        @{ Rotulo = 'SRSO (Inception)';       Campo = 'SrsoStatus' },
        @{ Rotulo = 'RFDS';                   Campo = 'RfdsStatus' }
    )) {
        $v = $R.($par.Campo)
        if ($v) {
            $limpo = "$v" -replace 'SYSTEM_SPECULATION_CONTROL_', '' -replace '_', ' '
            $l += Nova-Linha ("    {0} {1}" -f ($par.Rotulo + ' ').PadRight(29, '.'), $limpo) DarkGray
        }
    }
    return $l
}

function Comparar-ConfiguradoEmVigor {
    # O registro so vale depois de reiniciar. Comparamos o que ele pede com o que o
    # kernel informa estar fazendo agora; divergencia = reinicio pendente (na maioria
    # dos casos) ou falta de suporte de firmware/microcodigo.
    param($Mit, $R)
    $ov = [int64]0
    if ($Mit.OverrideEfetivo) { $ov = [int64]$Mit.Override }

    $itens = @(
        @{ Nome = 'Spectre v2 (BTI)';      Esperado = -not ($ov -band 1);        Real = $R.BTIWindowsSupportEnabled;            Aplicavel = ($R.BTIDisabledByNoHardwareSupport -ne $true) }
        @{ Nome = 'Meltdown (KVA Shadow)'; Esperado = -not ($ov -band 2);        Real = $R.KVAShadowWindowsSupportEnabled;      Aplicavel = ($R.KVAShadowRequired -eq $true) }
        @{ Nome = 'SSBD';                  Esperado = [bool]($ov -band 8);       Real = $R.SSBDWindowsSupportEnabledSystemWide; Aplicavel = ($R.SSBDHardwareVulnerable -eq $true) }
        @{ Nome = 'BHI';                   Esperado = [bool]($ov -band 8388608); Real = $R.BhbEnabled;                          Aplicavel = ((($ov -band 8388608) -ne 0) -and ($R.BhbDisabledNoHardwareSupport -ne $true)) }
    )

    $l = @(Nova-Linha '  Configurado no registro x em vigor no kernel:' White)
    $diverge = $false
    foreach ($i in $itens) {
        $rotulo = ($i.Nome + ' ').PadRight(24, '.')
        if (-not $i.Aplicavel) {
            $l += Nova-Linha ("    {0} nao se aplica a este hardware/configuracao" -f $rotulo) DarkGray
            continue
        }
        $conf = if ($i.Esperado) { 'ATIVO' } else { 'DESLIGADO' }
        if ($null -eq $i.Real) {
            $l += Nova-Linha ("    {0} configurado: {1,-9}  em vigor: desconhecido" -f $rotulo, $conf) DarkGray
            continue
        }
        $real = if ($i.Real -eq $true) { 'ATIVO' } else { 'DESLIGADO' }
        if ($conf -eq $real) {
            $l += Nova-Linha ("    {0} configurado: {1,-9}  em vigor: {2,-9}  OK" -f $rotulo, $conf, $real) Green
        } else {
            $diverge = $true
            $l += Nova-Linha ("    {0} configurado: {1,-9}  em vigor: {2,-9}  DIVERGE" -f $rotulo, $conf, $real) Yellow
        }
    }
    if ($diverge) {
        $l += Nova-Linha ''
        $l += Nova-Linha '  O registro pede uma coisa e o kernel esta fazendo outra.' Yellow
        $l += Nova-Linha '  Causa mais comum: falta REINICIAR desde a ultima alteracao.' Yellow
        $l += Nova-Linha '  Outras: firmware/microcodigo sem suporte ou politica de grupo.' Yellow
    }
    @{ Linhas = $l; Diverge = $diverge }
}

function Executar-VerificacaoOficial {
    if ($ModoRestrito) {
        Escrever-Linha '  O PowerShell esta em modo restrito (Constrained Language).' Yellow
        Escrever-Linha '  O modulo oficial usa Add-Type e nao carrega neste modo.' Yellow
        Escrever-Linha '  Rode a verificacao numa maquina/sessao sem WDAC/AppLocker restritivo.' Yellow
        $script:CodigoSaida = 1
        return
    }
    if (-not (Get-Module -ListAvailable -Name SpeculationControl -ErrorAction SilentlyContinue)) {
        Escrever-Linha '  Modulo SpeculationControl nao esta instalado.' Yellow
        Escrever-Linha '  Ele e oficial da Microsoft e serve apenas para VERIFICAR o estado;' Yellow
        Escrever-Linha '  nao altera nada no sistema. Vem do PowerShell Gallery (internet).' Yellow
        Escrever-Linha ''
        if ($Painel) { Escrever-Linha 'Use o botão Instalar módulo para obter o SpeculationControl.'; return }
        if (-not (Confirmar '  Instalar agora?')) {
            Escrever-Linha '  Sem o modulo nao ha verificacao oficial.' Yellow
            Escrever-Linha '  Instale quando quiser com: -Acao InstalarModulo' Yellow
            $script:CodigoSaida = 2
            return
        }
        Instalar-Modulo
        if ($WhatIfPreference) { return }
        if (-not (Get-Module -ListAvailable -Name SpeculationControl -ErrorAction SilentlyContinue)) {
            Escrever-Linha '  O modulo nao esta disponivel. Verifique a conexao e tente: -Acao InstalarModulo' Yellow
            if ($script:CodigoSaida -eq 0) { $script:CodigoSaida = 1 }
            return
        }
        Escrever-Linha ''
    }

    $res = Obter-ResultadoOficial
    if (-not $res) {
        Escrever-Linha ("  Sem verificacao oficial: {0}" -f $script:MotivoSemOficial) Yellow
        Escrever-Linha '  Sem dados nao ha como afirmar nada; nenhum estado foi avaliado.' Yellow
        $script:CodigoSaida = 1
        return
    }

    Escrever-Linha ''
    Escrever-Linha '  Verificacao oficial - Get-SpeculationControlSettings (Microsoft):' Cyan
    Escrever-Linha '  (legenda em KB4074629)' DarkGray
    Escrever-Linha ''
    $res | Format-List | Out-String -Width 200 | ForEach-Object { $_ -split "`r?`n" } |
        ForEach-Object { $_.TrimEnd() } | Where-Object { $_ } | ForEach-Object { Escrever-Linha $_ White }
    Escrever-Linha ''
    Mostrar-Linhas (Montar-ResumoOficial $res)
    Escrever-Linha ''
    Mostrar-Linhas (Comparar-ConfiguradoEmVigor (Obter-Mitigacoes) $res).Linhas
    Escrever-Linha ''
}

# ----------------------------------------------------------------------------
# Relatorio de estado
# ----------------------------------------------------------------------------
function Mostrar-Status {
    $sys = Obter-Sistema
    $mit = Obter-Mitigacoes

    Escrever-Linha ''
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha '  ESTADO DAS MITIGACOES DE EXECUCAO ESPECULATIVA' Cyan
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha ("  Sistema ....... {0}  {1}  build {2}" -f $sys.Nome, $sys.Versao, $sys.Build)
    if ($sys.NomeLegado) {
        Escrever-Linha ("                 (registro ProductName diz '{0}' - valor legado, ignorado)" -f $sys.NomeLegado) DarkGray
    }
    Escrever-Linha ("  CPU ........... {0}  [{1}]" -f $sys.Cpu, $sys.Fabricante)
    Escrever-Linha ("                 {0}" -f $sys.Nucleos)
    Escrever-Linha ("  Microcodigo ... {0}" -f $(if ($sys.Microcodigo) { $sys.Microcodigo } else { 'nao legivel' }))
    Escrever-Linha ("  VBS/HVCI ...... {0}" -f $sys.Vbs)
    Escrever-Linha ("  Hyper-V ....... {0}" -f $(if ($sys.HyperV) { 'instalado' } elseif ($sys.Hipervisor) { 'nao instalado (hipervisor ativo por causa do VBS)' } else { 'ausente' }))
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha ''

    if ($ModoRestrito) {
        Escrever-Linha '  AVISO: PowerShell em modo restrito (Constrained Language).' Yellow
        Escrever-Linha '  A leitura do registro funciona, mas a verificacao oficial nao.' Yellow
        Escrever-Linha ''
    }

    if ($sys.BuildInteiro -ge 26100) {
        Escrever-Linha ('  AVISO de escopo: o {0} (fonte deste script) lista como suportados' -f $FonteKB) Yellow
        Escrever-Linha ('  Windows 10 ate 22H2 e Windows 11 ate 23H2. Seu sistema e {0}, build {1},' -f $sys.Versao, $sys.Build) Yellow
        Escrever-Linha '  que esta ALEM dessa lista. As chaves mostradas sao as documentadas pela' Yellow
        Escrever-Linha '  Microsoft, mas a propria Microsoft nao declarou este build no artigo.' Yellow
        Escrever-Linha ''
    }

    Escrever-Linha '  Valores atuais no registro:' White
    if ($null -eq $mit.Override) {
        Escrever-Linha '    FeatureSettingsOverride     (ausente)' Green
    } else {
        Escrever-Linha ("    FeatureSettingsOverride     {0}  (0x{0:X8})" -f $mit.Override) White
    }
    if ($null -ne $mit.Mask) {
        Escrever-Linha ("    FeatureSettingsOverrideMask {0}  (0x{0:X8})" -f $mit.Mask) White
    } elseif ($null -ne $mit.Override) {
        Escrever-Linha '    FeatureSettingsOverrideMask (ausente)' Yellow
    }
    if ($null -ne $mit.MinVm) {
        Escrever-Linha ("    MinVmVersionForCpuBasedMitigations {0}" -f $mit.MinVm) White
    }
    if ($null -ne $mit.Legado) {
        Escrever-Linha ("    FeatureSettings             {0}  [chave legada]" -f $mit.Legado) DarkGray
    }
    if ($mit.AvisoMask) {
        Escrever-Linha ''
        Escrever-Linha ("  AVISO: {0}" -f $mit.AvisoMask) Yellow
    }
    Escrever-Linha ''

    # Interpretacao
    if ($null -eq $mit.Override) {
        Escrever-Linha '  Leitura: NENHUMA sobrescrita aplicada.' Green
        Escrever-Linha '  O Windows usa o padrão. Consulte o estado real na tela de CPU do WatchBits ou na verificação oficial.' Green
    } else {
        if (-not $mit.OverrideEfetivo) {
            Escrever-Linha '  Leitura: existe um Override, mas sem Mask valido ele provavelmente NAO tem efeito.' Yellow
            Escrever-Linha '  Use a verificacao oficial para confirmar o estado real.' Yellow
        } elseif ($mit.Override -eq 3) {
            Escrever-Linha '  Leitura: Spectre v2 e Meltdown DESATIVADOS.' Red
            Escrever-Linha '  Pelo KB4073119 (secao MDS/TAA) este mesmo valor tambem desliga MDS, TAA, SSBD e L1TF.' Red
            Escrever-Linha '  Isso e MENOS seguro que o padrao do Windows.' Red
        } elseif ($mit.Override -eq 0) {
            Escrever-Linha '  Configuração equivalente ao padrão de Spectre v2 e Meltdown. Confira a leitura do kernel.' Green
        } else {
            Escrever-Linha ("  Leitura: sobrescrita customizada (0x{0:X8})." -f $mit.Override) Yellow
        }

        $dec = Decodificar-Override -Valor $mit.Override
        if ($dec.Bits.Count -gt 0 -or $dec.Desconhecidos -ne 0) {
            Escrever-Linha ''
            Escrever-Linha '  Bits ativos neste valor:' DarkGray
            foreach ($b in $dec.Bits) { Escrever-Linha ("    {0,-26} {1}" -f $b.Nome, $b.Detalhe) DarkGray }
            if ($dec.Desconhecidos -ne 0) {
                Escrever-Linha ("    {0,-26} {1}" -f ('0x{0:X8}' -f $dec.Desconhecidos), 'bits nao documentados no KB') Yellow
            }
        }
        if ($mit.OverrideEfetivo -and (($mit.Override -band 3) -ne 0)) {
            Escrever-Linha ''
            Escrever-Linha '  ATENCAO: voce esta protegido ABAIXO do padrao de seguranca do Windows.' Red
        }
    }
    Escrever-Linha ''

    # Configurado x em vigor (so com o modulo oficial ja instalado; nada e instalado aqui).
    $res = Obter-ResultadoOficial
    if ($res) {
        $cmp = Comparar-ConfiguradoEmVigor $mit $res
        Mostrar-Linhas $cmp.Linhas
    } else {
        Escrever-Linha '  Configurado x em vigor: nao verificado.' DarkGray
        Escrever-Linha ("  Motivo: {0}" -f $script:MotivoSemOficial) DarkGray
        Escrever-Linha '  O que aparece acima e o que o REGISTRO pede; so vale apos reiniciar.' DarkGray
    }
    Escrever-Linha ''

    Mostrar-Linhas (Linhas-Padroes)
    Escrever-Linha ''

    if (-not $ModoRestrito -and -not $Verificar) {
        if ($res) {
            Escrever-Linha '  Detalhes completos da Microsoft: opcao [2] do menu ou -Acao Status -Verificar' DarkGray
        } else {
            Escrever-Linha '  Verificacao oficial da Microsoft: opcao [2] do menu ou -Acao Status -Verificar' DarkGray
            Escrever-Linha '  (Se o modulo faltar, o script pergunta antes de instalar.)' DarkGray
        }
        Escrever-Linha ''
    }

    return @{ Sistema = $sys; Mitigacoes = $mit }
}

# ----------------------------------------------------------------------------
# Backup / Restauracao
# ----------------------------------------------------------------------------
function Obter-ArquivosBackup {
    # Somente arquivos com o nome que o proprio script gera, agrupados pelo carimbo.
    if (-not (Test-Path -LiteralPath $PastaBackup)) { return @() }
    $lista = @()
    foreach ($a in @(Get-ChildItem -LiteralPath $PastaBackup -File -Force -ErrorAction SilentlyContinue)) {
        if ($a.Name -match '^(Memoria|Virtualizacao|Resumo)_(\d{8}_\d{6})\.(reg|txt)$') {
            $lista += @{ Carimbo = $Matches[2]; Tipo = $Matches[1]; Arquivo = $a }
        }
    }
    return $lista
}

function Obter-GruposBackup {
    $regs = @(Obter-ArquivosBackup | Where-Object { $_.Tipo -ne 'Resumo' })
    if ($regs.Count -eq 0) { return @() }
    # yyyyMMdd_HHmmss ordena corretamente como texto.
    return @($regs | Group-Object { $_.Carimbo } | Sort-Object Name -Descending)
}

function Formatar-Carimbo {
    param([string]$C)
    return ('{0}/{1}/{2} {3}:{4}:{5}' -f $C.Substring(6,2), $C.Substring(4,2), $C.Substring(0,4), $C.Substring(9,2), $C.Substring(11,2), $C.Substring(13,2))
}

function Limpar-BackupsAntigos {
    $grupos = @(Obter-ArquivosBackup | Group-Object { $_.Carimbo } | Sort-Object Name -Descending)
    if ($grupos.Count -le $MaxBackups) { return }
    foreach ($g in ($grupos | Select-Object -Skip $MaxBackups)) {
        foreach ($f in $g.Group) {
            try { Remove-Item -LiteralPath $f.Arquivo.FullName -Force -WhatIf:$false -ErrorAction Stop } catch { }
        }
    }
    Escrever-Linha ("  Backups antigos removidos (mantidos os {0} mais recentes)." -f $MaxBackups) DarkGray
}

function Fazer-Backup {
    param([switch]$Interno)

    if (-not (Testar-Administrador)) {
        if ($Interno) { return $false }
        if ($WhatIfPreference) {
            [void](Pode-Alterar $PastaBackup 'Gravar backup dos valores de mitigacao (exige administrador)')
            Marcar-NaoAlterado
            return $false
        }
        Escrever-Linha '  O backup fica numa pasta protegida e exige administrador. Abrindo janela elevada...' Yellow
        Iniciar-Elevado -ArgumentosExtras @('-Acao', 'Backup')
        return $false
    }
    if (-not $Interno -and -not (Pode-Alterar $PastaBackup 'Gravar backup dos valores de mitigacao')) {
        Marcar-NaoAlterado
        return $false
    }
    if (-not (Garantir-PastaProtegida)) {
        Escrever-Linha '  Backup cancelado: a pasta protegida nao pode ser preparada.' Red
        $script:CodigoSaida = 1
        return $false
    }

    # Dois backups no mesmo segundo (ex.: backup manual seguido de alteracao) teriam o
    # mesmo carimbo e o segundo sobrescreveria o primeiro.
    $carimbo = Get-Date -Format 'yyyyMMdd_HHmmss'
    while (@(Obter-ArquivosBackup | Where-Object { $_.Carimbo -eq $carimbo }).Count -gt 0) {
        Start-Sleep -Milliseconds 300
        $carimbo = Get-Date -Format 'yyyyMMdd_HHmmss'
    }
    $mit = Obter-Mitigacoes

    # O .reg contem SOMENTE os valores de mitigacao. Exportar a chave Memory
    # Management inteira arrastaria configuracoes sem relacao (pagefile, etc.).
    # Sem valor, nao incluimos a secao: o arquivo representa "valor ausente".
    $linhasMM = @('Windows Registry Editor Version 5.00', '')
    $valoresMM = @()
    if ($null -ne $mit.Override) { $valoresMM += ('"FeatureSettingsOverride"=dword:{0:x8}' -f $mit.Override) }
    if ($null -ne $mit.Mask)     { $valoresMM += ('"FeatureSettingsOverrideMask"=dword:{0:x8}' -f $mit.Mask) }
    if ($valoresMM.Count -gt 0)  { $linhasMM += "[$RegMM]"; $linhasMM += $valoresMM }

    $linhasVirt = @('Windows Registry Editor Version 5.00', '')
    if ($null -ne $mit.MinVm) {
        if ($mit.MinVm -notmatch '^\d{1,3}\.\d{1,3}$') {
            # Restaurar apaga os valores gerenciados antes de regravar; sem isto o valor
            # seria perdido. Recusamos o backup em vez de prometer o que nao guardamos.
            Escrever-Linha ("  ERRO: MinVmVersionForCpuBasedMitigations tem formato inesperado ('{0}')." -f $mit.MinVm) Red
            Escrever-Linha '  Corrija-o manualmente (o KB documenta "1.0") antes de usar este script.' Red
            $script:CodigoSaida = 1
            return $false
        }
        $linhasVirt += "[$RegVirt]"
        $linhasVirt += ('"MinVmVersionForCpuBasedMitigations"="{0}"' -f $mit.MinVm)
    }

    $arquivoMM   = Join-Path $PastaBackup "Memoria_$carimbo.reg"
    $arquivoVirt = Join-Path $PastaBackup "Virtualizacao_$carimbo.reg"
    $resumo      = Join-Path $PastaBackup "Resumo_$carimbo.txt"
    try {
        # Unicode (UTF-16LE com BOM) e o formato que o reg.exe/regedit le sem depender de codepage.
        $linhasMM   | Set-Content -LiteralPath $arquivoMM   -Encoding Unicode -WhatIf:$false -ErrorAction Stop
        $linhasVirt | Set-Content -LiteralPath $arquivoVirt -Encoding Unicode -WhatIf:$false -ErrorAction Stop
        @(
            "Gerado em: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
            "FeatureSettingsOverride:            $(if ($null -ne $mit.Override) { $mit.Override } else { '(ausente)' })"
            "FeatureSettingsOverrideMask:        $(if ($null -ne $mit.Mask) { $mit.Mask } else { '(ausente)' })"
            "FeatureSettings (legada):           $(if ($null -ne $mit.Legado) { $mit.Legado } else { '(ausente)' })"
            "MinVmVersionForCpuBasedMitigations: $(if ($null -ne $mit.MinVm) { $mit.MinVm } else { '(ausente)' })"
        ) | Set-Content -LiteralPath $resumo -Encoding UTF8 -WhatIf:$false -ErrorAction Stop
        foreach ($f in @($arquivoMM, $arquivoVirt, $resumo)) { & icacls $f /setowner '*S-1-5-32-544' /Q 2>&1 | Out-Null }
    } catch {
        Escrever-Linha ("  Falha ao gravar o backup: {0}" -f $_.Exception.Message) Red
        $script:CodigoSaida = 1
        return $false
    }

    foreach ($f in @($arquivoMM,$arquivoVirt)) {
        $checagem = Ler-BackupValidado -Arquivo (Get-Item -LiteralPath $f -ErrorAction Stop)
        if (-not $checagem.Ok) {
            Escrever-Linha ("  Backup inválido. " + $checagem.Motivo) Red
            $script:CodigoSaida = 1
            return $false
        }
    }
    Escrever-Linha ("  Backup gerado: {0}" -f $arquivoMM) Green
    Escrever-Linha ("  Backup gerado: {0}" -f $arquivoVirt) Green
    Escrever-Linha ("  Resumo:        {0}" -f $resumo) Green
    Limpar-BackupsAntigos
    if (-not $Interno) {
        Escrever-Linha ''
        Escrever-Linha '  Para restaurar depois: -Acao Restaurar' White
    }
    return $true
}

function Garantir-Backup {
    # Antes de QUALQUER escrita no registro.
    Escrever-Linha '  Criando backup de seguranca antes de alterar...' DarkGray
    if (-not (Fazer-Backup -Interno)) {
        Escrever-Linha '  ERRO: nao foi possivel gerar o backup. Alteracao cancelada por seguranca.' Red
        $script:CodigoSaida = 1
        return $false
    }
    return $true
}

function Ler-BackupValidado {
    # Aceita apenas o formato exato que Fazer-Backup gera: as duas chaves conhecidas
    # e os tres valores gerenciados, com tipos fixos. Qualquer outra linha invalida
    # o arquivo inteiro. O arquivo tambem precisa pertencer a Administradores/SYSTEM.
    param($Arquivo)
    $falha = { param($m) @{ Ok = $false; Motivo = $m; Valores = @() } }

    if (Testar-Reparse $Arquivo) { return (& $falha 'arquivo e um link') }
    if ($Arquivo.Length -gt 4096) { return (& $falha 'arquivo grande demais para ser um backup deste script') }
    $sddl = ''
    try { $sddl = (Get-Acl -LiteralPath $Arquivo.FullName -ErrorAction Stop).Sddl } catch { }
    if (-not (Testar-DonoConfiavel $sddl)) { return (& $falha 'o dono do arquivo nao e Administradores/SYSTEM') }

    try { $linhas = @(Get-Content -LiteralPath $Arquivo.FullName -ErrorAction Stop) }
    catch { return (& $falha ('nao foi possivel ler: {0}' -f $_.Exception.Message)) }

    $linhas = @($linhas | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' })
    if ($linhas.Count -eq 0 -or $linhas[0] -ne 'Windows Registry Editor Version 5.00') {
        return (& $falha 'cabecalho invalido')
    }

    $secao = ''
    $valores = @()
    $vistos = @()
    foreach ($ln in ($linhas | Select-Object -Skip 1)) {
        if ($ln -eq "[$RegMM]")   { $secao = 'MM';   continue }
        if ($ln -eq "[$RegVirt]") { $secao = 'Virt'; continue }
        if ($secao -eq 'MM' -and $ln -match '^"(FeatureSettingsOverride|FeatureSettingsOverrideMask)"=dword:([0-9a-fA-F]{8})$') {
            $nome = $Matches[1]
            # "0x0" + 8 digitos vira Int64, evitando que 0xFFFFFFFF seja lido como -1.
            $dados = [uint32]([int64]('0x0' + $Matches[2]))
            $valores += @{ Caminho = $ChaveMM; Nome = $nome; Tipo = 'REG_DWORD'; Dados = "$dados" }
        } elseif ($secao -eq 'Virt' -and $ln -match '^"MinVmVersionForCpuBasedMitigations"="(\d{1,3}\.\d{1,3})"$') {
            $nome = 'MinVmVersionForCpuBasedMitigations'
            $valores += @{ Caminho = $ChaveVirt; Nome = $nome; Tipo = 'REG_SZ'; Dados = $Matches[1] }
        } else {
            return (& $falha ("linha nao permitida: {0}" -f $ln))
        }
        if ($vistos -contains $nome) { return (& $falha ("valor repetido: {0}" -f $nome)) }
        $vistos += $nome
    }
    @{ Ok = $true; Motivo = ''; Valores = $valores }
}

function Apagar-ValoresGerenciados {
    foreach ($alvo in @(
        @{ Caminho = $ChaveMM;   Nome = 'FeatureSettingsOverride' },
        @{ Caminho = $ChaveMM;   Nome = 'FeatureSettingsOverrideMask' },
        @{ Caminho = $ChaveVirt; Nome = 'MinVmVersionForCpuBasedMitigations' }
    )) {
        if ($null -eq (Obter-ValorTexto -Caminho $alvo.Caminho -Nome $alvo.Nome)) { continue }
        & reg delete (Caminho-Reg $alvo.Caminho) /v $alvo.Nome /f 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { Escrever-Linha ("  Removido: {0}" -f $alvo.Nome) Green }
        else { Escrever-Linha ("  Falha ao remover: {0}" -f $alvo.Nome) Red; $script:CodigoSaida = 1 }
    }
}

function Restaurar-Backup {
    if (-not (Testar-Administrador)) {
        if ($WhatIfPreference) {
            Escrever-Linha '  -WhatIf sem administrador: os backups ficam numa pasta protegida e nao podem' Yellow
            Escrever-Linha '  ser listados. Nada foi alterado.' Yellow
            return
        }
        Escrever-Linha '  Restaurar exige administrador. Abrindo janela elevada...' Yellow
        $extras = @('-Acao', 'Restaurar')
        if ($Backup) { $extras += @('-Backup', $Backup) }
        Iniciar-Elevado -ArgumentosExtras $extras
        return
    }

    if (Test-Path -LiteralPath $PastaBackupAntiga) {
        Escrever-Linha ("  Nota: {0} (versao antiga do script) nao e usada:" -f $PastaBackupAntiga) DarkGray
        Escrever-Linha '  ela fica numa pasta que qualquer usuario pode alterar.' DarkGray
        Escrever-Linha ''
    }

    if (-not (Garantir-PastaProtegida)) { $script:CodigoSaida = 1; return }
    $grupos = @(Obter-GruposBackup)
    if ($grupos.Count -eq 0) {
        Escrever-Linha ("  Nenhum backup encontrado em {0}" -f $PastaBackup) Red
        $script:CodigoSaida = 1
        return
    }

    if ($Sim -and -not $Backup) {
        Escrever-Linha '  Com -Sim e preciso dizer qual backup: -Backup ultimo ou -Backup <yyyyMMdd_HHmmss>.' Red
        $script:CodigoSaida = 1
        return
    }

    $grupo = $null
    if ($Backup) {
        if ($Backup -eq 'ultimo') { $grupo = $grupos[0] }
        else { $grupo = $grupos | Where-Object { $_.Name -eq $Backup } | Select-Object -First 1 }
        if (-not $grupo) {
            Escrever-Linha ("  Backup {0} nao encontrado." -f $Backup) Red
            $script:CodigoSaida = 1
            return
        }
    } else {
        Escrever-Linha '  Backups disponiveis:' White
        for ($i = 0; $i -lt $grupos.Count; $i++) {
            Escrever-Linha ("    [{0}] {1}   ({2} arquivo(s))" -f ($i + 1), (Formatar-Carimbo $grupos[$i].Name), $grupos[$i].Count) White
        }
        $escolha = Read-Host '  Qual backup restaurar? (numero, ou vazio para cancelar)'
        if ([string]::IsNullOrWhiteSpace($escolha)) { Escrever-Linha '  Cancelado.' Yellow; $script:CodigoSaida = 2; return }
        if ($escolha -notmatch '^\d{1,3}$' -or [int]$escolha -lt 1 -or [int]$escolha -gt $grupos.Count) {
            Escrever-Linha '  Numero invalido. Nada foi alterado.' Red
            $script:CodigoSaida = 1
            return
        }
        $grupo = $grupos[[int]$escolha - 1]
    }

    # Valida tudo ANTES de mexer em qualquer coisa. O grupo precisa ter os dois arquivos:
    # sem o de Virtualizacao, nao saberiamos se o MinVm existia e ele seria apagado.
    $tipos = @($grupo.Group | ForEach-Object { $_.Tipo })
    if ($tipos -notcontains 'Memoria' -or $tipos -notcontains 'Virtualizacao') {
        Escrever-Linha ("  Backup {0} incompleto (precisa de Memoria_ e Virtualizacao_). Nada foi alterado." -f $grupo.Name) Red
        $script:CodigoSaida = 1
        return
    }
    $valores = @()
    foreach ($item in $grupo.Group) {
        if ($item.Tipo -eq 'Resumo') { continue }
        $v = Ler-BackupValidado -Arquivo $item.Arquivo
        if (-not $v.Ok) {
            Escrever-Linha ("  Backup recusado ({0}): {1}" -f $item.Arquivo.Name, $v.Motivo) Red
            Escrever-Linha '  Nada foi alterado.' Red
            $script:CodigoSaida = 1
            return
        }
        $valores += $v.Valores
    }

    Escrever-Linha ''
    Escrever-Linha ("  Backup de {0} contem:" -f (Formatar-Carimbo $grupo.Name)) White
    if ($valores.Count -eq 0) {
        Escrever-Linha '    (nenhum valor: restaura o padrao do Windows, sem sobrescritas)' White
    } else {
        foreach ($v in $valores) { Escrever-Linha ("    {0} = {1}" -f $v.Nome, $v.Dados) White }
    }
    Escrever-Linha ''
    if (-not (Confirmar ("  Restaurar o backup de {0}?" -f (Formatar-Carimbo $grupo.Name)))) {
        Escrever-Linha '  Cancelado.' Yellow
        $script:CodigoSaida = 2
        return
    }
    if (-not (Pode-Alterar 'Registro (mitigacoes)' ("Restaurar backup {0}" -f $grupo.Name))) { Marcar-NaoAlterado; return }

    # Backup do estado atual antes de mexer: assim uma restauracao errada e reversivel.
    if (-not (Garantir-Backup)) { return }

    # Os valores sao gravados um a um (nada de "reg import"): apagamos os gerenciados
    # e recriamos apenas os que existiam no backup.
    Apagar-ValoresGerenciados
    $falhou = $false
    foreach ($v in $valores) {
        & reg add (Caminho-Reg $v.Caminho) /v $v.Nome /t $v.Tipo /d $v.Dados /f 2>&1 | Out-Null
        if ($LASTEXITCODE -eq 0) { Escrever-Linha ("  Gravado: {0} = {1}" -f $v.Nome, $v.Dados) Green }
        else { Escrever-Linha ("  Falha ao gravar: {0}" -f $v.Nome) Red; $falhou = $true }
    }
    if ($falhou) {
        $script:CodigoSaida = 1
        Escrever-Linha '  Uma gravacao falhou. O backup de seguranca desta rodada pode reverter.' Yellow
    }
    Escrever-Linha ''
    Escrever-Linha '  Reinicie o computador para que os valores valham.' Yellow
    Escrever-Linha '  (O script nao reinicia voce. Reinicie quando quiser.)' DarkGray
}

# ----------------------------------------------------------------------------
# Alteracao
# ----------------------------------------------------------------------------
function Resolver-Perfil {
    # Junta um ou mais perfis num so valor (OR dos bits).
    param([string[]]$Nomes)
    $lista = @()
    foreach ($n in @($Nomes)) {
        foreach ($parte in ("$n" -split '[,;\s]+')) {
            $p = $parte.Trim().ToLower()
            if ($p -and $lista -notcontains $p) { $lista += $p }
        }
    }
    $erro = { param($m) @{ Erro = $m } }
    if ($lista.Count -eq 0) { return (& $erro 'Nenhum perfil informado.') }
    foreach ($p in $lista) {
        if (@($Perfis.Keys) -notcontains $p) { return (& $erro ("Perfil desconhecido: {0}" -f $p)) }
    }
    if ($lista -contains 'padrao' -and $lista.Count -gt 1) {
        return (& $erro "O perfil 'padrao' apaga as sobrescritas e nao pode ser combinado com outros.")
    }

    $valor = [int64]0
    $aplica = @('Intel', 'AMD', 'ARM')
    $minVm = $false
    $reduzida = $false
    $maior = $false
    foreach ($p in $lista) {
        $d = $Perfis[$p]
        $valor = $valor -bor [int64]$d.Valor
        $aplica = @($aplica | Where-Object { $d.Aplica -contains $_ })
        if ($d.MinVm) { $minVm = $true }
        if ($d.Seguranca -eq 'REDUZIDA') { $reduzida = $true }
        if ($d.Seguranca -eq 'MAIOR') { $maior = $true }
    }
    if ($aplica.Count -eq 0) {
        return (& $erro ("Estes perfis sao de fabricantes diferentes e nao combinam: {0}" -f ($lista -join ', ')))
    }
    $seguranca = 'Padrao'
    if ($reduzida) { $seguranca = 'REDUZIDA' } elseif ($maior) { $seguranca = 'MAIOR' }

    $nome = $Perfis[$lista[0]].Nome
    if ($lista.Count -gt 1) { $nome = 'Combinacao: ' + ($lista -join ' + ') }

    @{
        Erro      = ''
        Nomes     = $lista
        Nome      = $nome
        Valor     = [uint32]$valor
        Apagar    = [bool]$Perfis[$lista[0]].Apagar
        Seguranca = $seguranca
        Aplica    = $aplica
        MinVm     = $minVm
    }
}

function Listar-Perfis {
    Escrever-Linha '  Perfis disponiveis (combine com virgula: -Perfil amd-btc,amd-inception):' White
    foreach ($chave in $Perfis.Keys) {
        Escrever-Linha ("    {0,-20} {1}" -f $chave, $Perfis[$chave].Nome) White
    }
}

function Definir-Perfil {
    param([string[]]$Nomes)

    $perfil = Resolver-Perfil -Nomes $Nomes
    if ($perfil.Erro) {
        Escrever-Linha ("  {0}" -f $perfil.Erro) Red
        Escrever-Linha ''
        Listar-Perfis
        $script:CodigoSaida = 1
        return
    }

    if ($Painel) {
        $fabricanteAtual = (Obter-Sistema).Fabricante
        if ($perfil.Aplica -notcontains $fabricanteAtual) { throw 'O fabricante atual não corresponde aos perfis escolhidos.' }
    }
    # A elevacao vem ANTES de qualquer pergunta: voce confirma uma unica vez, ja na
    # janela elevada. Em -WhatIf nao elevamos: so descrevemos.
    if (-not (Testar-Administrador) -and -not $WhatIfPreference) {
        Escrever-Linha '  Alterar o registro exige administrador. Abrindo janela elevada...' Yellow
        Iniciar-Elevado -ArgumentosExtras @('-Acao', 'Definir', '-Perfil', ($perfil.Nomes -join ','))
        return
    }

    $sys = Obter-Sistema
    $mit = Obter-Mitigacoes

    Escrever-Linha ''
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha ("  APLICAR: {0}" -f $perfil.Nome) Cyan
    Escrever-Linha '==================================================================' Cyan
    if ($perfil.Apagar) {
        Escrever-Linha '  Acao ......... APAGAR FeatureSettingsOverride, FeatureSettingsOverrideMask' White
        Escrever-Linha '                 e MinVmVersionForCpuBasedMitigations' White
        Escrever-Linha '                 (padrao real do Windows: sem sobrescrita; gravar 0 seria diferente)' White
    } else {
        Escrever-Linha ("  Novo valor ... FeatureSettingsOverride = {0}  (0x{0:X8})" -f $perfil.Valor) White
        Escrever-Linha '                 FeatureSettingsOverrideMask = 3' White
    }
    Escrever-Linha ("  Seguranca .... {0}" -f $perfil.Seguranca) White
    Escrever-Linha ("  Vale para .... {0}" -f ($perfil.Aplica -join ' e ')) White
    Escrever-Linha ''
    Escrever-Linha ("  Valor atual .. {0}" -f $(if ($null -eq $mit.Override) { '(ausente = padrao do Windows)' } else { "$($mit.Override) (0x$('{0:X8}' -f $mit.Override))" })) DarkGray

    if ($sys.Fabricante -eq 'Desconhecido') {
        Escrever-Linha ''
        Escrever-Linha '  AVISO: nao foi possivel identificar o fabricante do processador.' Yellow
    } elseif ($perfil.Aplica -notcontains $sys.Fabricante) {
        Escrever-Linha ''
        Escrever-Linha ("  AVISO: este perfil e para {0}. Seu processador e {1}." -f ($perfil.Aplica -join ' e '), $sys.Fabricante) Yellow
    }
    if ($perfil.Seguranca -eq 'REDUZIDA') {
        Escrever-Linha ''
        Escrever-Linha '  AVISO: este perfil deixa voce MAIS EXPOSTO que o padrao do Windows.' Red
        Escrever-Linha '  Recomendado apenas em maquina isolada da rede e sem dados sensiveis.' Red
    }

    Escrever-Linha ''
    if (-not (Confirmar '  Confirma a alteracao?')) {
        Escrever-Linha '  Cancelado. Nada foi alterado.' Yellow
        $script:CodigoSaida = 2
        return
    }

    $descricao = if ($perfil.Apagar) { 'Apagar FeatureSettingsOverride, FeatureSettingsOverrideMask e MinVmVersionForCpuBasedMitigations' }
                 else { 'FeatureSettingsOverride = {0} (0x{0:X8}), FeatureSettingsOverrideMask = 3' -f $perfil.Valor }
    if (-not (Pode-Alterar (Caminho-Reg $ChaveMM) $descricao)) { Marcar-NaoAlterado; return }

    # Sem backup garantido, nao se altera nada.
    if (-not (Garantir-Backup)) { return }

    try {
        if ($perfil.Apagar) {
            # Voltar ao padrao NAO e gravar Override=0: e apagar as chaves.
            Apagar-ValoresGerenciados
        } else {
            & reg add (Caminho-Reg $ChaveMM) /v FeatureSettingsOverride /t REG_DWORD /d "$($perfil.Valor)" /f 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "reg add FeatureSettingsOverride retornou $LASTEXITCODE" }
            & reg add (Caminho-Reg $ChaveMM) /v FeatureSettingsOverrideMask /t REG_DWORD /d 3 /f 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "reg add FeatureSettingsOverrideMask retornou $LASTEXITCODE" }

            # O KB4073119 exige este valor JUNTO do bloco MDS/TAA (72, 8264, 8396872)
            # quando o papel Hyper-V esta instalado, para os guests receberem a mitigacao.
            if ($perfil.MinVm -and $sys.HyperV) {
                & reg add (Caminho-Reg $ChaveVirt) /v MinVmVersionForCpuBasedMitigations /t REG_SZ /d '1.0' /f 2>&1 | Out-Null
                if ($LASTEXITCODE -eq 0) {
                    Escrever-Linha '  Hyper-V instalado: MinVmVersionForCpuBasedMitigations = "1.0" (exigido pelo KB).' DarkGray
                    Escrever-Linha '  Se ha VMs rodando, desligue-as por completo e reinicie para o host aplicar a mitigacao.' DarkGray
                } else {
                    Escrever-Linha '  Falha ao gravar MinVmVersionForCpuBasedMitigations.' Red
                    $script:CodigoSaida = 1
                }
            }
        }

        Escrever-Linha ''
        Escrever-Linha '  Aplicado.' Green
        Escrever-Linha '  Reinicie o computador para que o novo valor passe a valer.' Yellow
        Escrever-Linha '  O script NAO reinicia voce automaticamente.' DarkGray
    } catch {
        Escrever-Linha ("  ERRO: {0}" -f $_.Exception.Message) Red
        $script:CodigoSaida = 1
    }
}

function Remover-Sobrescritas {
    # Eleva antes de perguntar: uma unica confirmacao, na janela elevada.
    if (-not (Testar-Administrador) -and -not $WhatIfPreference) {
        Escrever-Linha '  Remover sobrescritas exige administrador. Abrindo janela elevada...' Yellow
        Iniciar-Elevado -ArgumentosExtras @('-Acao', 'Remover')
        return
    }

    $mit = Obter-Mitigacoes
    Escrever-Linha ''
    Escrever-Linha '  Isso apaga as sobrescritas e devolve o Windows ao padrao:' White
    Escrever-Linha '  A proteção efetiva após a reinicialização depende do Windows e da CPU.' White
    Escrever-Linha ''
    if ($null -eq $mit.Override -and $null -eq $mit.Mask -and $null -eq $mit.MinVm) {
        Escrever-Linha '  Nada a remover: o Windows ja esta no padrao.' Green
        return
    }
    if ($null -ne $mit.Override) { Escrever-Linha ("  Sera apagado: FeatureSettingsOverride = $($mit.Override)") DarkGray }
    if ($null -ne $mit.Mask)     { Escrever-Linha ("  Sera apagado: FeatureSettingsOverrideMask = $($mit.Mask)") DarkGray }
    if ($null -ne $mit.MinVm)    { Escrever-Linha ("  Sera apagado: MinVmVersionForCpuBasedMitigations = $($mit.MinVm)") DarkGray }

    Escrever-Linha ''
    if (-not (Confirmar '  Confirma a remocao?')) { Escrever-Linha '  Cancelado.' Yellow; $script:CodigoSaida = 2; return }
    if (-not (Pode-Alterar 'Registro (mitigacoes)' 'Apagar as sobrescritas de mitigacao')) { Marcar-NaoAlterado; return }
    if (-not (Garantir-Backup)) { return }

    Apagar-ValoresGerenciados
    Escrever-Linha ''
    Escrever-Linha '  Reinicie o computador quando quiser para concluir.' Yellow
}

# ----------------------------------------------------------------------------
# Modulo oficial
# ----------------------------------------------------------------------------
function Instalar-Modulo {
    if (-not (Pode-Alterar 'SpeculationControl' 'Install-Module do PowerShell Gallery (escopo do usuario)')) { Marcar-NaoAlterado; return }
    Escrever-Linha '  Instalando o modulo oficial SpeculationControl (PowerShell Gallery)...' White
    Escrever-Linha '  Ele e da Microsoft e serve para VERIFICAR o estado, nao para alterar.' DarkGray
    # O PowerShell Gallery exige TLS 1.2; o .NET de versoes antigas do Windows 10
    # pode nao habilitar por padrao. Melhor esforco (bloqueado em modo restrito).
    try { [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12 } catch { }
    try {
        Install-Module -Name SpeculationControl -Repository PSGallery -Force -Scope CurrentUser -ErrorAction Stop
        Escrever-Linha '  Instalado.' Green
        $script:CacheOficial = $null
    } catch {
        Escrever-Linha ("  Falha: {0}" -f $_.Exception.Message) Red
        Escrever-Linha '  Verifique sua conexao e se o PowerShell Gallery esta acessivel.' Yellow
        $script:CodigoSaida = 1
    }
}

# ----------------------------------------------------------------------------
# Relatorio em arquivo
# ----------------------------------------------------------------------------
function Gerar-Relatorio {
    $arquivo = Join-Path $PastaRelatorio ("Relatorio_{0}.txt" -f (Get-Date -Format 'yyyyMMdd_HHmmss'))
    if ($Painel) { $arquivo = $script:DestinoCpu }
    if (-not (Pode-Alterar $arquivo 'Gravar relatorio')) { Marcar-NaoAlterado; return }

    $sys = Obter-Sistema
    $mit = Obter-Mitigacoes
    $linhas = @(
        'Relatorio de Mitigacoes de Execucao Especulativa'
        '================================================='
        "Gerado em:   $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
        "Sistema:     $($sys.Nome) $($sys.Versao)  build $($sys.Build)"
        "CPU:         $($sys.Cpu)  [$($sys.Fabricante)]  ($($sys.Nucleos))"
        "Microcodigo: $($sys.Microcodigo)"
        "VBS/HVCI:    $($sys.Vbs)"
        "Hyper-V:     $(if ($sys.HyperV) { 'instalado' } else { 'nao instalado' })  (hipervisor ativo: $($sys.Hipervisor))"
        "PowerShell:  $($PSVersionTable.PSVersion)  modo de linguagem: $($ExecutionContext.SessionState.LanguageMode)"
        ''
        'Valores atuais no registro:'
        "  FeatureSettingsOverride:            $(if ($null -ne $mit.Override) { "$($mit.Override) (0x$('{0:X8}' -f $mit.Override))" } else { '(ausente)' })"
        "  FeatureSettingsOverrideMask:        $(if ($null -ne $mit.Mask) { $mit.Mask } else { '(ausente)' })"
        "  MinVmVersionForCpuBasedMitigations: $(if ($null -ne $mit.MinVm) { $mit.MinVm } else { '(ausente)' })"
        "  FeatureSettings (legada):           $(if ($null -ne $mit.Legado) { $mit.Legado } else { '(ausente)' })"
    )
    if ($mit.AvisoMask) { $linhas += ''; $linhas += "AVISO: $($mit.AvisoMask)" }
    if ($null -ne $mit.Override) {
        $dec = Decodificar-Override -Valor $mit.Override
        $linhas += ''
        $linhas += 'Bits ativos:'
        foreach ($b in $dec.Bits) { $linhas += "  $($b.Nome) - $($b.Detalhe)" }
        if ($dec.Desconhecidos -ne 0) { $linhas += ('  0x{0:X8} - bits nao documentados no KB' -f $dec.Desconhecidos) }
        if ($mit.OverrideEfetivo -and (($mit.Override -band 3) -ne 0)) {
            $linhas += ''
            $linhas += 'ATENCAO: ha mitigacoes basicas DESATIVADAS - abaixo do padrao do Windows.'
        }
    }
    $linhas += ''
    $linhas += @(Linhas-Padroes | ForEach-Object { $_.Texto })
    $linhas += ''

    $res = Obter-ResultadoOficial
    if ($res) {
        $linhas += @((Comparar-ConfiguradoEmVigor $mit $res).Linhas | ForEach-Object { $_.Texto })
        $linhas += ''
        $linhas += @(Montar-ResumoOficial $res | ForEach-Object { $_.Texto })
        $linhas += ''
        $linhas += 'Saida completa de Get-SpeculationControlSettings (legenda em KB4074629):'
        $linhas += @($res | Format-List | Out-String -Width 200 | ForEach-Object { $_ -split "`r?`n" } | ForEach-Object { $_.TrimEnd() } | Where-Object { $_ })
    } else {
        $linhas += "Verificacao oficial: nao incluida ($($script:MotivoSemOficial))"
    }

    try {
        if (-not $Painel -and -not (Test-Path -LiteralPath $PastaRelatorio)) {
            New-Item -ItemType Directory -Path $PastaRelatorio -WhatIf:$false -ErrorAction Stop | Out-Null
        }
        if($Painel -and $script:WatchBitsEN){$linhas=@($linhas | ForEach-Object { Convert-WatchBitsDiagnostico $_ })}
        $linhas | Set-Content -LiteralPath $arquivo -Encoding UTF8 -WhatIf:$false -ErrorAction Stop
        Escrever-Linha ("  Relatorio salvo em: {0}" -f $arquivo) Green
    } catch {
        Escrever-Linha ("  Falha ao gravar o relatorio: {0}" -f $_.Exception.Message) Red
        $script:CodigoSaida = 1
    }
}

# ----------------------------------------------------------------------------
# Ajuda
# ----------------------------------------------------------------------------
function Mostrar-Ajuda {
    Escrever-Linha ''
    Escrever-Linha '  MODO NORMAL:' Cyan
    Escrever-Linha '    Sem parametros, o script abre o menu interativo.' White
    Escrever-Linha '    .\Mitigacoes_Execucao_Especulativa.ps1' White
    Escrever-Linha ''
    Escrever-Linha '  MODO PARAMETRO (para automatizar ou chamar de outro script):' Cyan
    Escrever-Linha '    -Acao Status [-Verificar]           Estado atual (somente leitura)' White
    Escrever-Linha '    -Acao Backup                        Salva os valores atuais (pasta protegida)' White
    Escrever-Linha '    -Acao Restaurar [-Backup ultimo|<yyyyMMdd_HHmmss>]' White
    Escrever-Linha '    -Acao Definir -Perfil <nome>[,<nome>...]' White
    Escrever-Linha '    -Acao Remover                       Volta ao padrao do Windows' White
    Escrever-Linha '    -Acao Relatorio                     Gera .txt com o estado' White
    Escrever-Linha '    -Acao InstalarModulo' White
    Escrever-Linha ''
    Escrever-Linha '    -WhatIf   mostra o que seria feito, sem alterar nada' White
    Escrever-Linha '    -Confirm  confirmacao no padrao do PowerShell' White
    Escrever-Linha '    -Sim      sem perguntas; espera a janela elevada e devolve o codigo dela' White
    Escrever-Linha ''
    Escrever-Linha '  CODIGOS DE SAIDA: 0 ok | 1 erro | 2 cancelado | 3 continua na janela elevada' Cyan
    Escrever-Linha ''
    Escrever-Linha '  PERFIS:' Cyan
    Listar-Perfis
    Escrever-Linha ''
    Escrever-Linha '  ARQUIVOS:' DarkGray
    Escrever-Linha ("    Backups:    {0}" -f $PastaBackup) DarkGray
    Escrever-Linha ("    Relatorios: {0}" -f $PastaRelatorio) DarkGray
    Escrever-Linha ("    Log:        {0}" -f $ArquivoLog) DarkGray
    Escrever-Linha ''
    Escrever-Linha '  FONTES:' DarkGray
    Escrever-Linha ("    {0} e KB4074629." -f $FonteKB) DarkGray
    Escrever-Linha '    Este script nao promete ganho de desempenho. Ele apenas aplica' DarkGray
    Escrever-Linha '    valores documentados e mostra o que voce tem.' DarkGray
    Escrever-Linha ''
}

# ----------------------------------------------------------------------------
# Menu interativo
# ----------------------------------------------------------------------------
function Obter-ResumoCurto {
    $mit = Obter-Mitigacoes
    if ($null -eq $mit.Override) {
        return 'Sem sobrescrita: o Windows usa o padrão para a CPU.'
    }
    if (-not $mit.OverrideEfetivo) {
        return ("Override=0x{0:X8} sem Mask valido -> provavelmente sem efeito (padrao)" -f $mit.Override)
    }
    $v2 = if (($mit.Override -band 1) -eq 1) { 'DESLIGADO' } else { 'ATIVO' }
    $md = if (($mit.Override -band 2) -eq 2) { 'DESLIGADO' } else { 'ATIVO' }
    $extra = ''
    if (($mit.Override -band 3) -ne 0) { $extra = '   <- ABAIXO do padrao do Windows' }
    return ("Override=0x{0:X8}  ->  Spectre v2 {1}, Meltdown {2}{3}" -f $mit.Override, $v2, $md, $extra)
}

function Pausar {
    if ($Sim) { return }
    Write-Host ''
    Write-Host '  Pressione qualquer tecla para voltar ao menu...' -NoNewline -ForegroundColor DarkGray
    # ReadKey falha sem console proprio (entrada encaminhada, sessao remota, modo
    # restrito). Nesse caso cai para Read-Host, que sempre funciona.
    try { [void][System.Console]::ReadKey($true) }
    catch { try { Read-Host | Out-Null } catch { } }
}

function Executar-Menu {
    $sair = $false
    while (-not $sair) {
        $sys = Obter-Sistema
        $elevado = Testar-Administrador

        Clear-Host
        Escrever-Linha '==================================================================' Cyan
        Escrever-Linha '   MITIGACOES DE EXECUCAO ESPECULATIVA  (Spectre / Meltdown)' Cyan
        Escrever-Linha '             Windows 10 e Windows 11 - KB4073119' Cyan
        Escrever-Linha '==================================================================' Cyan
        Escrever-Linha ("  Sistema .. {0} {1}  build {2}" -f $sys.Nome, $sys.Versao, $sys.Build) White
        Escrever-Linha ("  CPU ...... {0}  [{1}]" -f $sys.Cpu, $sys.Fabricante) White
        Escrever-Linha ("  Admin .... {0}" -f $(if ($elevado) { 'sim' } else { 'nao - e pedido automaticamente quando precisar' })) $(if ($elevado) { 'Green' } else { 'DarkGray' })
        if ($ModoRestrito) {
            Escrever-Linha '  Modo ..... RESTRITO (Constrained Language): verificacao oficial indisponivel' Yellow
        }
        Escrever-Linha '------------------------------------------------------------------' DarkGray
        Escrever-Linha ("  Estado .. {0}" -f (Obter-ResumoCurto)) White
        Escrever-Linha '==================================================================' Cyan
        Escrever-Linha ''
        Escrever-Linha '   SOMENTE LEITURA' White
        Escrever-Linha '    [1]  Ver estado das mitigacoes' White
        Escrever-Linha '    [2]  Verificacao oficial da Microsoft (modulo SpeculationControl)' White
        Escrever-Linha '    [3]  Gerar relatorio em .txt' White
        Escrever-Linha ''
        Escrever-Linha '   SEGURANCA DO REGISTRO' White
        Escrever-Linha '    [4]  Fazer backup dos valores atuais' White
        Escrever-Linha '    [5]  Restaurar um backup' White
        Escrever-Linha ''
        Escrever-Linha '   ALTERAR  (exige reiniciar depois)' Yellow
        Escrever-Linha '    [6]  Aplicar um perfil de mitigacao (ou combinar varios)' Yellow
        Escrever-Linha '    [7]  Remover sobrescritas (voltar ao padrao do Windows)' Yellow
        Escrever-Linha ''
        Escrever-Linha '    [8]  Instalar modulo SpeculationControl' White
        Escrever-Linha '    [9]  Ajuda e lista de perfis' White
        Escrever-Linha ''
        Escrever-Linha '    [0]  Sair' White
        Escrever-Linha ''

        $opcao = Read-Host '  Escolha uma opcao'

        switch ($opcao) {
            '1' { Mostrar-Status | Out-Null; Pausar }
            '2' { Executar-VerificacaoOficial; Pausar }
            '3' { Gerar-Relatorio; Pausar }
            '4' { Fazer-Backup | Out-Null; Pausar }
            '5' { Restaurar-Backup; Pausar }
            '6' { Executar-Submenu-Perfis }
            '7' { Remover-Sobrescritas; Pausar }
            '8' { Instalar-Modulo; Pausar }
            '9' { Mostrar-Ajuda; Pausar }
            '0' { $sair = $true }
            default {
                Escrever-Linha ''
                Escrever-Linha '  Opcao invalida.' Red
                Start-Sleep -Seconds 1
            }
        }
        # Cache da verificacao oficial vale so dentro de uma acao.
        $script:CacheOficial = $null
    }
    Escrever-Linha ''
    Escrever-Linha '  Encerrado. Nada mais foi alterado.' DarkGray
    Escrever-Linha ''
}

function Executar-Submenu-Perfis {
    Clear-Host
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha '   APLICAR PERFIL DE MITIGACAO' Cyan
    Escrever-Linha '==================================================================' Cyan
    Escrever-Linha ("  Estado atual: {0}" -f (Obter-ResumoCurto)) White
    Escrever-Linha ''
    Escrever-Linha '  ATENCAO: alterar exige reiniciar o computador para valer.' Yellow
    Escrever-Linha '  O script nao reinicia voce. A decisao de reiniciar e sua.' Yellow
    Escrever-Linha ''

    $lista = @($Perfis.Keys)
    for ($i = 0; $i -lt $lista.Count; $i++) {
        $p = $Perfis[$lista[$i]]
        $cor = if ($p.Seguranca -eq 'REDUZIDA') { 'Red' } else { 'White' }
        Escrever-Linha ("    [{0,2}]  {1,-20} {2}" -f ($i + 1), $lista[$i], $p.Nome) $cor
        Escrever-Linha ("            {0,-20} seguranca: {1}   vale para: {2}" -f '', $p.Seguranca, ($p.Aplica -join ' e ')) DarkGray
    }
    Escrever-Linha ''
    Escrever-Linha '    [ 0]  Voltar ao menu' White
    Escrever-Linha ''
    Escrever-Linha '  Para combinar, separe por virgula. Ex.: 10,11,3' DarkGray
    Escrever-Linha ''

    $escolha = Read-Host '  Qual perfil?'
    if ([string]::IsNullOrWhiteSpace($escolha) -or $escolha.Trim() -eq '0') { return }
    $nomes = @()
    foreach ($parte in ($escolha -split '[,;\s]+' | Where-Object { $_ })) {
        if ($parte -notmatch '^\d{1,2}$' -or [int]$parte -lt 1 -or [int]$parte -gt $lista.Count) {
            Escrever-Linha ''
            Escrever-Linha ("  Opcao invalida: {0}" -f $parte) Red
            Start-Sleep -Seconds 1
            return
        }
        $nomes += $lista[[int]$parte - 1]
    }
    Definir-Perfil -Nomes $nomes
    Pausar
}

# ----------------------------------------------------------------------------
# Principal
# ----------------------------------------------------------------------------

# Interface do WatchBits. Os valores e as funções de configuração vêm do script fornecido.
# As preferências são passadas somente ao processo desta janela.
$script:WatchBitsEN=$env:WATCHBITS_UI_LANG -eq 'en'
$script:WatchBitsDark=$env:WATCHBITS_UI_THEME -eq 'dark'
function Get-WatchBitsTexto([string]$Pt,[string]$En) {
    if($script:WatchBitsEN){return $En}
    return $Pt
}

function Convert-WatchBitsDiagnostico([string]$texto) {
    if(-not $script:WatchBitsEN){return $texto}
    $pares=[ordered]@{
        'ESTADO DAS MITIGACOES DE EXECUCAO ESPECULATIVA'='SPECULATIVE EXECUTION MITIGATIONS'
        'Relatorio de Mitigacoes de Execucao Especulativa'='Speculative execution mitigations report'
        'Gerado em'='Generated'
        'Sistema .......'='System ........'
        'Sistema:   '='System:    '
        'registro ProductName diz'='registry ProductName says'
        'valor legado, ignorado'='legacy value, ignored'
        ' nucleos / '=' cores / '
        'Microcodigo'='Microcode  '
        'nao legivel'='unreadable'
        'Indisponivel'='Unavailable'
        'Ativo'='On'
        'Desativado'='Off'
        'Preparado'='Configured'
        'nao instalado (hipervisor ativo por causa do VBS)'='not installed (VBS hypervisor running)'
        'nao instalado'='not installed'
        'instalado'='installed'
        'hipervisor ativo'='hypervisor running'
        'modo de linguagem'='language mode'
        'ausente'='not set'
        'AVISO de escopo: o '='Scope warning: '
        ' (fonte deste script) lista como suportados'=' (source of this script) lists support for'
        'Windows 10 ate 22H2 e Windows 11 ate 23H2. Seu sistema e '='Windows 10 through 22H2 and Windows 11 through 23H2. Your system is '
        'que esta ALEM dessa lista. As chaves mostradas sao as documentadas pela'='which is outside that list. The keys shown are documented by'
        'Microsoft, mas a propria Microsoft nao declarou este build no artigo.'='Microsoft, but that article does not list this build.'
        'Valores atuais no registro'='Current registry settings'
        '[chave legada]'='[legacy key]'
        '(legada)'='(legacy)'
        'AVISO:'='WARNING:'
        'Leitura: NENHUMA sobrescrita aplicada.'='No override is set.'
        'O Windows usa o padrão. Consulte o estado real na tela de CPU do WatchBits ou na verificação oficial.'='Windows uses defaults. Check actual status in CPU mitigations or use Microsoft check.'
        'Leitura: existe um Override, mas sem Mask valido ele provavelmente NAO tem efeito.'='An override exists but may not take effect without a valid mask.'
        'Use a verificacao oficial para confirmar o estado real.'='Use Microsoft check to confirm the actual status.'
        'Leitura: Spectre v2 e Meltdown DESATIVADOS.'='Requested settings: Spectre v2 and Meltdown off.'
        'Pelo KB4073119 (secao MDS/TAA) este mesmo valor tambem desliga MDS, TAA, SSBD e L1TF.'='KB4073119 (MDS/TAA section) also associates this value with disabling MDS, TAA, SSBD and L1TF.'
        'Isso e MENOS seguro que o padrao do Windows.'='This is LESS secure than the Windows default.'
        'Configuração equivalente ao padrão de Spectre v2 e Meltdown. Confira a leitura do kernel.'='Equivalent to the default for Spectre v2 and Meltdown. Check kernel status.'
        'Leitura: sobrescrita customizada'='Custom override'
        'Bits ativos neste valor:'='Set bits in this value:'
        'bits nao documentados no KB'='bits not documented in the KB article'
        'ATENCAO: voce esta protegido ABAIXO do padrao de seguranca do Windows.'='WARNING: protection is below the Windows security baseline.'
        'Configurado x em vigor: nao verificado.'='Configured vs. effective settings: not verified.'
        'Motivo: '='Reason: '
        'modulo SpeculationControl not installed.'='SpeculationControl module not installed.'
        'O que aparece acima e o que o REGISTRO pede; so vale apos reiniciar.'='The registry settings above take effect after a restart.'
        'Padroes do Windows conforme '='Windows defaults according to '
        'ATIVO por padrao'='ON by default'
        'ATIVO, sem opcao de desligar'='ON, always enabled'
        'DESLIGADO por padrao'='OFF by default'
        'ATIVOS por padrao'='ON by default'
        'Verificacao oficial da Microsoft: opcao [2] do menu ou -Acao Status -Verificar'='Select Microsoft check for an independent reading.'
        'Detalhes completos da Microsoft: opcao [2] do menu ou -Acao Status -Verificar'='Select Microsoft check for full details.'
        '(Se o modulo faltar, o script pergunta antes de instalar.)'='(Module installation requires confirmation.)'
        'Modulo SpeculationControl nao esta installed.'='The SpeculationControl module is not installed.'
        'Ele e oficial da Microsoft e serve apenas para VERIFICAR o estado;'='This Microsoft module checks the current status.'
        'nao altera nada no sistema. Vem do PowerShell Gallery (internet).'='It comes from PowerShell Gallery and does not change settings.'
        'Use o botão Instalar módulo para obter o SpeculationControl.'='Choose Install module to get SpeculationControl.'
        'Verificacao oficial: nao incluida'='Microsoft check: not included'
        'Relatorio salvo em: '='Report saved to: '
        'Confirma a alteracao?'='Confirm the change?'
        'Confirma a remocao?'='Confirm removal?'
        'Restaurar o backup de '='Restore the backup from '
        'Cancelado.'='Canceled.'
        'Nada foi alterado.'='No changes made.'
    }
    foreach($chave in $pares.Keys){ $texto=$texto.Replace($chave,$pares[$chave]) }
    return $texto
}

function Show-WatchBitsCpuHelp {
    Escrever-Linha 'CPU PROFILES'
    Escrever-Linha ''
    Escrever-Linha 'Status shows registry settings. For the effective state, see CPU mitigations in WatchBits or select Microsoft check.'
    Escrever-Linha 'Select a profile to preview the proposed changes. Windows defaults is exclusive. Combining profiles replaces the full current override.'
    Escrever-Linha 'Red labels indicate reduced protection. Restart manually after a change and check the actual status. Performance gains are not guaranteed.'
    Escrever-Linha ''
    foreach($c in $script:BotoesCpu) {
        Escrever-Linha ($c.Tag+'   ·   '+$script:DescricoesCpu[$c.Tag])
    }
    Escrever-Linha ''
    Escrever-Linha 'Applying or restoring settings requires administrator rights. WatchBits creates a backup before changes. To restore, choose a backup by date and review the confirmation.'
}

function Confirmar-PainelCpu {
    param([string]$Mensagem)
    $detalhe=Convert-WatchBitsDiagnostico $script:HistoricoCpu.ToString().Trim()
    if($script:AcaoCpu -eq 'Aplicar') { $detalhe=$script:ResumoSelecao }
    if($detalhe.Length -gt 1050) { $detalhe=$detalhe.Substring(0,1050)+'…' }
    $corpo=$detalhe+[Environment]::NewLine+[Environment]::NewLine+(Convert-WatchBitsDiagnostico $Mensagem.Trim())
    return ([Windows.MessageBox]::Show($script:TelaCpu,$corpo,(Get-WatchBitsTexto 'WatchBits  ·  Confirmar ação' 'WatchBits  ·  Confirm action'),'YesNo','Warning','No') -eq 'Yes')
}

function Atualizar-CopiasCpu {
    $uiCpu.Copias.Items.Clear()
    if(Testar-Administrador) {
        foreach($g in @(Obter-GruposBackup)){
            $tipos=@($g.Group | ForEach-Object { $_.Tipo })
            if($tipos -contains 'Memoria' -and $tipos -contains 'Virtualizacao') {
                $opcao=New-Object Windows.Controls.ComboBoxItem
                $opcao.Content=Formatar-Carimbo $g.Name
                $opcao.Tag=$g.Name
                [void]$uiCpu.Copias.Items.Add($opcao)
            }
        }
    }
    if($uiCpu.Copias.Items.Count -gt 0){$uiCpu.Copias.SelectedIndex=0}
    $uiCpu.Restaurar.IsEnabled=($uiCpu.Copias.Items.Count -gt 0)
    $uiCpu.Copias.IsEnabled=$uiCpu.Restaurar.IsEnabled
}
function Obter-EscolhaCpu {
    return @($script:BotoesCpu | Where-Object { $_.IsChecked } | ForEach-Object {$_.Tag})
}
function Formatar-ValorCpu($Numero) {
    if($null -eq $Numero){ return (Get-WatchBitsTexto 'ausente' 'not set') }
    return ('{0}  (0x{0:X8})' -f $Numero)
}
function Obter-PlanoCpu {
    $ids=@(Obter-EscolhaCpu)
    if(-not $ids.Count) { throw (Get-WatchBitsTexto 'Selecione pelo menos um perfil.' 'Select at least one profile.') }
    $res=Resolver-Perfil -Nomes $ids
    if($res.Erro) {throw $res.Erro}
    if($res.Aplica -notcontains $script:SistemaCpu.Fabricante){throw (Get-WatchBitsTexto 'Seleção incompatível com o processador.' 'This selection is incompatible with your CPU.')}
    $atual=Obter-Mitigacoes
    $nota=@(
        (Get-WatchBitsTexto 'PERFIS   ·   ' 'PROFILES   ·   ')+($ids -join ' + ')
        ''
        (Get-WatchBitsTexto 'Valores atuais no Registro' 'Current registry settings')
        '  Override       '+(Formatar-ValorCpu $atual.Override)
        (Get-WatchBitsTexto '  Máscara        ' '  Mask           ')+(Formatar-ValorCpu $atual.Mask)
        (Get-WatchBitsTexto '  Versão de VM   ' '  VM version     ')+$(if($null -eq $atual.MinVm){(Get-WatchBitsTexto 'ausente' 'not set')}else{$atual.MinVm})
        ''
        (Get-WatchBitsTexto 'Configuração solicitada' 'Requested settings')
    )
    if($res.Apagar) { $nota+=(Get-WatchBitsTexto '  Remover as substituições e a preferência de VM para voltar ao padrão do Windows.' '  Remove the overrides and VM preference to restore Windows defaults.') }
    else {
        $nota+=('  Override       '+(Formatar-ValorCpu $res.Valor))
        $nota+=(Get-WatchBitsTexto '  Máscara        3' '  Mask           3')
        if($res.MinVm -and $script:SistemaCpu.HyperV) { $nota+=(Get-WatchBitsTexto '  Versão de VM   1.0' '  VM version     1.0') }
        $nota+=''
        foreach($id in $ids){ $nota+='• '+$script:DescricoesCpu[$id] }
        $nota+=''
        $nota+=(Get-WatchBitsTexto 'A combinação substitui o valor atual inteiro. Opções anteriores fora da seleção podem deixar de valer.' 'This combination replaces the entire current value. Previous options outside this selection may no longer apply.')
    }
    if($res.Seguranca -eq 'REDUZIDA') { $nota+=(Get-WatchBitsTexto 'Este perfil reduz a proteção da CPU.' 'This profile reduces CPU protection.') }
    if($res.Valor -band 8192) { $nota+=(Get-WatchBitsTexto 'A seleção pede Hyper-Threading desativado.' 'This selection requests Hyper-Threading to be disabled.') }
    $nota+=''
    $nota+=(Get-WatchBitsTexto 'O script exige backup antes da alteração. Reinicie manualmente e confira o estado real no WatchBits.' 'The script requires a backup before any change. Restart manually and verify the actual status in WatchBits.')
    return ($nota -join [Environment]::NewLine)
}
function Atualizar-SelecaoCpu {
    param($Mudou)
    if($script:ReorganizandoCpu){return}
    $script:ReorganizandoCpu=$true
    try {
        if($null -ne $Mudou -and $Mudou.IsChecked) {
            foreach($b in $script:BotoesCpu) {
                if($b -ne $Mudou -and ($Mudou.Tag -eq 'padrao' -or $b.Tag -eq 'padrao')) { $b.IsChecked=$false }
            }
        }
        $ids=@(Obter-EscolhaCpu)
        $uiCpu.Simular.IsEnabled=($ids.Count -gt 0)
        $uiCpu.Aplicar.IsEnabled=($ids.Count -gt 0 -and (Testar-Administrador))
        $uiCpu.Aviso.Foreground=$(if($script:WatchBitsDark){'#C5D8F4'}else{'#435977'})
        $uiCpu.Aviso.Text=(Get-WatchBitsTexto 'A prévia mostra o que será substituído no Registro.' 'Preview shows which registry settings would change.')
        if($ids.Count -gt 0){
            $r=Resolver-Perfil -Nomes $ids
            if($r.Erro) {throw $r.Erro}
            $alertas=@()
            if($r.Seguranca -eq 'REDUZIDA'){$alertas+=(Get-WatchBitsTexto 'Reduz a proteção da CPU.' 'Reduces CPU protection.')}
            if($r.Valor -band 8192){$alertas+=(Get-WatchBitsTexto 'Solicita Hyper-Threading desligado.' 'Requests that Hyper-Threading be turned off.')}
            if($alertas.Count){ $uiCpu.Aviso.Text=($alertas -join ' '); $uiCpu.Aviso.Foreground=$(if($script:WatchBitsDark){'#FF96A0'}else{'#A12A27'}) }
            $script:ResumoSelecao=Obter-PlanoCpu
            $uiCpu.TituloLeitura.Text=(Get-WatchBitsTexto 'Prévia da seleção' 'Selection preview')
            $uiCpu.Saida.Text=$script:ResumoSelecao
            $uiCpu.Saida.ScrollToHome()
        } else {
            $script:ResumoSelecao=''
            $uiCpu.TituloLeitura.Text=(Get-WatchBitsTexto 'Sem seleção' 'No selection')
            $uiCpu.Saida.Text=(Get-WatchBitsTexto 'Use Estado para conferir a configuração ou marque um perfil para visualizar as mudanças.' 'Use Status to check current settings or select a profile to preview changes.')
        }
    } catch {
        $uiCpu.Aplicar.IsEnabled=$false
        $uiCpu.Saida.Text=$_.Exception.Message
    } finally { $script:ReorganizandoCpu=$false }
}

function Executar-AcaoCpu([string]$Operacao) {
    $script:AcaoCpu=$Operacao
    $script:CacheOficial=$null
    $script:CodigoSaida=0
    $script:SomenteConsulta=$Operacao -in 'Estado','Verificar','Ajuda','Simular'
    [void]$script:HistoricoCpu.Clear()
    $script:TelaCpu.Cursor=[Windows.Input.Cursors]::Wait
    $escrita=$Operacao -in 'Aplicar','Guardar','Restaurar'
    try {
        if($escrita -and -not (Testar-Administrador)) {throw (Get-WatchBitsTexto 'Reabra o WatchBits como administrador.' 'Reopen WatchBits as administrator.')}
        switch($Operacao){
            'Estado' {Mostrar-Status | Out-Null}
            'Verificar' {Executar-VerificacaoOficial}
            'Ajuda' {if($script:WatchBitsEN){Show-WatchBitsCpuHelp}else{Mostrar-Ajuda}}
            'Simular' {Atualizar-SelecaoCpu $null; return}
            'Limpar' {
                foreach($b in $script:BotoesCpu){$b.IsChecked=$false}
                Atualizar-SelecaoCpu $null
                return
            }
            'Copiar' {[Windows.Clipboard]::SetText($uiCpu.Saida.Text);return}
            'Guardar' {Fazer-Backup | Out-Null}
            'Restaurar' {
                if(-not $uiCpu.Copias.SelectedItem){throw (Get-WatchBitsTexto 'Escolha uma cópia completa.' 'Choose a complete backup.')}
                $script:Backup=[string]$uiCpu.Copias.SelectedItem.Tag
                if($script:Backup -notmatch '^\d{8}_\d{6}$'){throw (Get-WatchBitsTexto 'Identificação de backup inválida.' 'Invalid backup ID.')}
                Restaurar-Backup
            }
            'Salvar' {
                $dialogo=New-Object Microsoft.Win32.SaveFileDialog
                $dialogo.Filter=(Get-WatchBitsTexto 'Relatório de CPU (*.txt)|*.txt' 'CPU report (*.txt)|*.txt')
                $dialogo.FileName='WatchBits-CPU-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.txt'
                if(-not $dialogo.ShowDialog($script:TelaCpu)){return}
                if([IO.Path]::GetExtension($dialogo.FileName) -ne '.txt'){throw (Get-WatchBitsTexto 'Use a extensão .txt.' 'Use the .txt extension.')}
                $script:DestinoCpu=$dialogo.FileName
                Gerar-Relatorio
            }

            'Modulo' {
                if(-not (Confirmar-PainelCpu (Get-WatchBitsTexto 'Instalar o módulo SpeculationControl da PowerShell Gallery para o usuário atual?' 'Install the SpeculationControl module from PowerShell Gallery for the current user?'))){return}
                Instalar-Modulo
            }
            'Aplicar' {
                $script:ResumoSelecao=Obter-PlanoCpu
                $escolhidos=@(Obter-EscolhaCpu)
                if($escolhidos -contains 'padrao') {Remover-Sobrescritas}
                else { Definir-Perfil -Nomes $escolhidos }
                if($script:CodigoSaida -eq 0) {
                    $r=Resolver-Perfil -Nomes $escolhidos
                    $lido=Obter-Mitigacoes
                    if($r.Apagar) {
                        if($null -ne $lido.Override -or $null -ne $lido.Mask -or $null -ne $lido.MinVm) { throw (Get-WatchBitsTexto 'A remoção não foi confirmada pelo Windows.' 'Windows did not confirm the removal.') }
                    } elseif($lido.Override -ne $r.Valor -or $lido.Mask -ne 3 -or
                        ($r.MinVm -and $script:SistemaCpu.HyperV -and $lido.MinVm -ne '1.0')){
                        throw (Get-WatchBitsTexto 'A configuração lida não corresponde à seleção. Confira o estado e o backup.' 'The settings read back do not match your selection. Check status and backup.')
                    }
                    Escrever-Linha (Get-WatchBitsTexto 'Preferências conferidas no Registro. Confira o estado efetivo após reiniciar.' 'Preferences verified in the registry. Check the actual status after restarting.')
                }
            }
        }
        if($escrita){ Atualizar-CopiasCpu }
        $uiCpu.TituloLeitura.Text=switch($script:CodigoSaida){
            1 {(Get-WatchBitsTexto 'Não foi possível concluir' 'Unable to complete')}
            2 {(Get-WatchBitsTexto 'Operação cancelada' 'Operation canceled')}
            default {$script:TitulosCpu[$Operacao]}
        }
        $uiCpu.Saida.Text=$script:HistoricoCpu.ToString().Trim()
        if($Operacao -in 'Estado','Verificar','Salvar') { $uiCpu.Saida.Text=Convert-WatchBitsDiagnostico $uiCpu.Saida.Text }
        if($escrita -and $Operacao -ne 'Guardar'){$uiCpu.Saida.ScrollToEnd()}else{$uiCpu.Saida.ScrollToHome()}
    } catch {
        $uiCpu.TituloLeitura.Text=(Get-WatchBitsTexto 'Falha na operação' 'Operation failed')
        $uiCpu.Saida.Text=$script:HistoricoCpu.ToString()+[Environment]::NewLine+$_.Exception.Message
        $uiCpu.Saida.ScrollToEnd()
    } finally {
        $script:TelaCpu.Cursor=$null
        $script:CacheOficial=$null
    }
}
function Inicializar-PainelCpu {
    Add-Type -AssemblyName PresentationFramework
    $script:HistoricoCpu=New-Object System.Text.StringBuilder
    $script:ReorganizandoCpu=$false
    $script:SomenteConsulta=$true
    $script:SistemaCpu=Obter-Sistema
    $script:DescricoesCpu=@{
        'padrao'=(Get-WatchBitsTexto 'Padrão do Windows' 'Windows defaults')
        'desligar-v2'=(Get-WatchBitsTexto 'Desativar Spectre v2' 'Disable Spectre v2')
        'desligar-tudo'=(Get-WatchBitsTexto 'Desativar o conjunto de mitigações' 'Disable the mitigation set')
        'ssbd'=(Get-WatchBitsTexto 'Ativar SSBD, Spectre v2 e Meltdown' 'Enable SSBD, Spectre v2 and Meltdown')
        'amd-arm-v2'=(Get-WatchBitsTexto 'Spectre v2 entre usuário e kernel' 'Spectre v2 between user and kernel')
        'amd-completo'=(Get-WatchBitsTexto 'Spectre v2 e SSBD para AMD' 'Spectre v2 and SSBD for AMD')
        'intel-full'=(Get-WatchBitsTexto 'Mitigações Intel com HT' 'Intel mitigations with HT')
        'intel-full-semht'=(Get-WatchBitsTexto 'Mitigações Intel sem HT' 'Intel mitigations without HT')
        'intel-bhi'='Branch History Injection (BHI)'
        'intel-completo'=(Get-WatchBitsTexto 'Mitigações Intel e BHI sem HT' 'Intel mitigations and BHI without HT')
        'amd-btc'='Branch Type Confusion (BTC)'
        'amd-inception'='Inception (SRSO)'
    }
    $script:TitulosCpu=@{
        'Estado'=(Get-WatchBitsTexto 'Estado e configuração' 'Status and settings')
        'Verificar'=(Get-WatchBitsTexto 'Verificação da Microsoft' 'Microsoft check')
        'Ajuda'=(Get-WatchBitsTexto 'Perfis e opções do script' 'Profiles and options')
        'Guardar'=(Get-WatchBitsTexto 'Backup criado' 'Backup created')
        'Restaurar'=(Get-WatchBitsTexto 'Restauração' 'Restore')
        'Salvar'=(Get-WatchBitsTexto 'Relatório de CPU' 'CPU report')
        'Modulo'=(Get-WatchBitsTexto 'Módulo SpeculationControl' 'SpeculationControl module')
        'Aplicar'=(Get-WatchBitsTexto 'Resultado da configuração' 'Settings result')
    }
    $vigiaMarkup=@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 Title="WatchBits  ·  Perfis de CPU" Width="1110" Height="790" MinWidth="870" MinHeight="585"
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
    <Style TargetType="ComboBoxItem">
      <Setter Property="Padding" Value="9,6"/>
      <Setter Property="Foreground" Value="#243B58"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="ComboBoxItem">
            <Border x:Name="Linha" Background="Transparent" Padding="{TemplateBinding Padding}" CornerRadius="4">
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsSelected" Value="True"><Setter TargetName="Linha" Property="Background" Value="#EEF2F8"/></Trigger>
              <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Linha" Property="Background" Value="#DFEBFF"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
    <Style TargetType="ComboBox">
      <Setter Property="Foreground" Value="#243B58"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="ComboBox">
            <Grid>
              <ToggleButton Focusable="False" ClickMode="Press" IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                <ToggleButton.Template>
                  <ControlTemplate TargetType="ToggleButton">
                    <Border x:Name="Borda" CornerRadius="6" BorderThickness="1" BorderBrush="#CAD5E3" Background="#F7F9FD">
                      <Path Data="M0,0 L4,4 L8,0" StrokeThickness="1.4" Stroke="#435878" HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,11,0"/>
                    </Border>
                    <ControlTemplate.Triggers>
                      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Borda" Property="BorderBrush" Value="#5487E9"/></Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </ToggleButton.Template>
              </ToggleButton>
              <ContentPresenter Margin="10,4,26,4" IsHitTestVisible="False" VerticalAlignment="Center" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
              <Popup Name="PART_Popup" IsOpen="{TemplateBinding IsDropDownOpen}" Placement="Bottom" AllowsTransparency="True" Focusable="False">
                <Border CornerRadius="6" Margin="0,3" Padding="3" BorderThickness="1" BorderBrush="#CAD5E3" Background="#FFFFFF" MinWidth="{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}">
                  <ScrollViewer MaxHeight="{TemplateBinding MaxDropDownHeight}" VerticalScrollBarVisibility="Auto">
                    <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained"/>
                  </ScrollViewer>
                </Border>
              </Popup>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.5"/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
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
  <Border DockPanel.Dock="Top" Background="White" Padding="23,16">
   <DockPanel>
    <Border DockPanel.Dock="Right" CornerRadius="9" Background="#E6EEFF" Padding="13,7" VerticalAlignment="Center">
     <TextBlock x:Name="Permissao" FontWeight="SemiBold" Foreground="#184BA2"/>
    </Border>
    <StackPanel>
      <TextBlock Text="Mitigações de execução especulativa" FontSize="22" FontWeight="SemiBold" LineHeight="31"/>
      <TextBlock x:Name="Hardware" Foreground="#4F6380"/>
    </StackPanel>
   </DockPanel>
  </Border>
  <Border DockPanel.Dock="Bottom" Background="White" Padding="23,14">
   <DockPanel>
     <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
       <Button x:Name="Guardar" Content="Criar backup"/>
       <ComboBox x:Name="Copias" Width="185" VerticalContentAlignment="Center" Padding="8,5" AutomationProperties.Name="Backup por data"/>
       <Button x:Name="Restaurar" Content="Restaurar" Margin="8,0,0,0"/>
     </StackPanel>
     <StackPanel VerticalAlignment="Center" Margin="0,0,12,0">
      <TextBlock x:Name="Rodape" FontSize="13" Foreground="#344963"/>
     </StackPanel>
   </DockPanel>
  </Border>
  <Grid Margin="18,15,18,3">
    <Grid.ColumnDefinitions><ColumnDefinition Width="39*" MinWidth="336"/><ColumnDefinition Width="14"/><ColumnDefinition Width="61*"/></Grid.ColumnDefinitions>
    <Border Style="{StaticResource Cartao}">
     <DockPanel>
       <TextBlock DockPanel.Dock="Top" x:Name="TituloPerfis" FontSize="18" FontWeight="SemiBold" LineHeight="25"/>
       <TextBlock DockPanel.Dock="Top" Text="Escolha um ou combine perfis compatíveis." Foreground="#475C79" Margin="0,4,0,10" FontSize="13"/>
       <StackPanel DockPanel.Dock="Bottom">
         <TextBlock x:Name="Aviso" Margin="0,10,0,9" Foreground="#435977" FontSize="13"/>
         <WrapPanel>
          <Button x:Name="Simular" Content="Prévia"/>
          <Button x:Name="Aplicar" Content="Aplicar seleção" Background="#007F9E" Foreground="White"/>
          <Button x:Name="Limpar" Content="Limpar" Padding="8,7" Margin="0"/>
         </WrapPanel>
       </StackPanel>
       <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
          <StackPanel x:Name="Opcoes"/>
       </ScrollViewer>
     </DockPanel>
    </Border>
    <Border Grid.Column="2" Style="{StaticResource Cartao}">
     <DockPanel>
       <TextBlock DockPanel.Dock="Top" x:Name="TituloLeitura" FontSize="18" FontWeight="SemiBold" LineHeight="25"/>
       <WrapPanel DockPanel.Dock="Top" Margin="0,11,0,4">
         <Button x:Name="Estado" Content="Estado" Margin="0,0,6,6"/>
         <Button x:Name="Verificar" Content="Verificação oficial" Margin="0,0,6,6"/>
         <Button x:Name="Salvar" Content="Salvar TXT" Margin="0,0,6,6"/>
         <Button x:Name="Ajuda" Content="Ajuda" Margin="0,0,0,6"/>
       </WrapPanel>
       <WrapPanel DockPanel.Dock="Bottom" Margin="0,10,0,0">
         <Button x:Name="Modulo" Content="Instalar módulo"/>
         <Button x:Name="Copiar" Content="Copiar texto"/>
       </WrapPanel>
       <TextBox x:Name="Saida" IsReadOnly="True" Background="#F5F8FD" Foreground="#1A344F" FontFamily="Consolas"
         FontSize="13" BorderThickness="0" Padding="10" VerticalScrollBarVisibility="Auto"
         HorizontalScrollBarVisibility="Disabled" TextWrapping="Wrap" AutomationProperties.Name="Detalhes"/>
     </DockPanel>
    </Border>
  </Grid>
 </DockPanel>
</Window>
'@
    if($script:WatchBitsEN){
        $vigiaMarkup=$vigiaMarkup.Replace('Title="WatchBits  ·  Perfis de CPU"','Title="WatchBits  ·  CPU profiles"')
        $vigiaMarkup=$vigiaMarkup.Replace('Text="Mitigações de execução especulativa"','Text="Speculative execution mitigations"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Criar backup"','Content="Create backup"')
        $vigiaMarkup=$vigiaMarkup.Replace('AutomationProperties.Name="Backup por data"','AutomationProperties.Name="Backup by date"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Restaurar"','Content="Restore"')
        $vigiaMarkup=$vigiaMarkup.Replace('Text="Escolha um ou combine perfis compatíveis."','Text="Select a profile or combine compatible profiles."')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Prévia"','Content="Preview"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Aplicar seleção"','Content="Apply selection"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Limpar"','Content="Clear"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Estado"','Content="Status"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Verificação oficial"','Content="Microsoft check"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Salvar TXT"','Content="Save TXT"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Ajuda"','Content="Help"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Instalar módulo"','Content="Install module"')
        $vigiaMarkup=$vigiaMarkup.Replace('Content="Copiar texto"','Content="Copy text"')
        $vigiaMarkup=$vigiaMarkup.Replace('AutomationProperties.Name="Detalhes"','AutomationProperties.Name="Details"')
    }
    if($script:WatchBitsDark){
        $vigiaMarkup=$vigiaMarkup.Replace('#F3F6FB','#101820')
        $vigiaMarkup=$vigiaMarkup.Replace('#162944','#EFF6FF')
        $vigiaMarkup=$vigiaMarkup.Replace('#C9D6EA','#445978')
        $vigiaMarkup=$vigiaMarkup.Replace('#174A9B','#A8CCFF')
        $vigiaMarkup=$vigiaMarkup.Replace('#2E65CF','#8CACED')
        $vigiaMarkup=$vigiaMarkup.Replace('#D9E3F1','#31435B')
        $vigiaMarkup=$vigiaMarkup.Replace('#243B58','#E2ECFD')
        $vigiaMarkup=$vigiaMarkup.Replace('#EEF2F8','#233348')
        $vigiaMarkup=$vigiaMarkup.Replace('#DFEBFF','#224578')
        $vigiaMarkup=$vigiaMarkup.Replace('#CAD5E3','#445978')
        $vigiaMarkup=$vigiaMarkup.Replace('#F7F9FD','#111C2B')
        $vigiaMarkup=$vigiaMarkup.Replace('#435878','#C5D8F4')
        $vigiaMarkup=$vigiaMarkup.Replace('#5487E9','#8CACED')
        $vigiaMarkup=$vigiaMarkup.Replace('#FFFFFF','#182332')
        $vigiaMarkup=$vigiaMarkup.Replace('#98A7BC','#9AADCD')
        $vigiaMarkup=$vigiaMarkup.Replace('#E6EEFF','#223F69')
        $vigiaMarkup=$vigiaMarkup.Replace('#184BA2','#A8CCFF')
        $vigiaMarkup=$vigiaMarkup.Replace('#4F6380','#B7C8DF')
        $vigiaMarkup=$vigiaMarkup.Replace('#344963','#CBDCF3')
        $vigiaMarkup=$vigiaMarkup.Replace('#475C79','#C4D6EF')
        $vigiaMarkup=$vigiaMarkup.Replace('#435977','#C5D8F4')
        $vigiaMarkup=$vigiaMarkup.Replace('#007F9E','#36C5F0')
        $vigiaMarkup=$vigiaMarkup.Replace('#F5F8FD','#111C2B')
        $vigiaMarkup=$vigiaMarkup.Replace('#1A344F','#E2ECFD')
        $vigiaMarkup=$vigiaMarkup.Replace('Background="White"','Background="#182332"').Replace('Property="Background" Value="White"','Property="Background" Value="#182332"')
    }
    [xml]$layoutCpu=$vigiaMarkup
    $script:TelaCpu=[Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $layoutCpu))
    $script:TelaCpu.Height=[Math]::Min($script:TelaCpu.Height,[Windows.SystemParameters]::WorkArea.Height-18)
    $script:TelaCpu.Width=[Math]::Min($script:TelaCpu.Width,[Windows.SystemParameters]::WorkArea.Width-18)
    $script:uiCpu=@{}
    foreach($id in 'Hardware','Permissao','TituloPerfis','Opcoes','Aviso','Saida','TituloLeitura','Rodape','Copias','Simular','Limpar','Copiar') {
        $script:uiCpu[$id]=$script:TelaCpu.FindName($id)
    }
    foreach($id in @($script:TitulosCpu.Keys)+@('Simular','Limpar','Copiar')){
        $controle=$script:TelaCpu.FindName($id)
        $script:uiCpu[$id]=$controle
        $controle.Add_Click({param($botao,$evento) Executar-AcaoCpu $botao.Name})
    }
    $admin=Testar-Administrador
    $sys=$script:SistemaCpu
    $uiCpu.Hardware.Text=($sys.Cpu+'   ·   '+$sys.Nome+' '+$sys.Versao)
    $uiCpu.TituloPerfis.Text=(Get-WatchBitsTexto 'Perfis para ' 'Profiles for ')+$sys.Fabricante
    $uiCpu.Permissao.Text=if($admin){(Get-WatchBitsTexto 'Administrador' 'Administrator')}else{(Get-WatchBitsTexto 'Consulta e prévia' 'Read and preview')}
    $uiCpu.Rodape.Text=if($admin){(Get-WatchBitsTexto 'Backup automático antes de alterar. Reinicie manualmente.' 'Automatic backup before changes. Restart manually.')}else{(Get-WatchBitsTexto 'Para aplicar ou restaurar, abra o WatchBits como administrador.' 'To apply or restore settings, run WatchBits as administrator.')}
    $uiCpu.Guardar.IsEnabled=$admin
    $script:BotoesCpu=@()
    foreach($id in $Perfis.Keys) {
        $d=$Perfis[$id]
        if($d.Aplica -notcontains $sys.Fabricante){continue}
        $c=New-Object Windows.Controls.CheckBox
        $c.Tag=$id
        $c.ToolTip=if($script:WatchBitsEN){$script:DescricoesCpu[$id]}else{$d.Nome}
        $c.Margin='0,3,2,4'
        $c.VerticalContentAlignment='Center'
        $c.Padding='5,0,0,0'
        $rotulo=New-Object Windows.Controls.StackPanel
        $titulo=New-Object Windows.Controls.TextBlock
        $titulo.Text=$script:DescricoesCpu[$id]
        $titulo.FontWeight='SemiBold'
        $titulo.Foreground=if($d.Seguranca -eq 'REDUZIDA'){$(if($script:WatchBitsDark){'#FF96A0'}else{'#AB2534'})}else{$(if($script:WatchBitsDark){'#E2ECFD'}else{'#1A3558'})}
        $legenda=New-Object Windows.Controls.TextBlock
        $legenda.FontSize=12
        $legenda.Foreground=$(if($script:WatchBitsDark){'#B7C8DF'}else{'#52647C'})
        $legenda.Text=$id
        if($d.Seguranca -eq 'REDUZIDA'){$legenda.Text+=(Get-WatchBitsTexto '  ·  Proteção reduzida' '  ·  Reduced protection')}
        if($d.Apagar){$legenda.Text+=(Get-WatchBitsTexto '  ·  Remover substituições' '  ·  Remove overrides')}
        [void]$rotulo.Children.Add($titulo)
        [void]$rotulo.Children.Add($legenda)
        $c.Content=$rotulo
        $c.Add_Checked({param($controle,$evento) Atualizar-SelecaoCpu $controle})
        $c.Add_Unchecked({param($controle,$evento) Atualizar-SelecaoCpu $controle})
        [void]$uiCpu.Opcoes.Children.Add($c)
        $script:BotoesCpu+=$c
    }
    Atualizar-CopiasCpu
    Atualizar-SelecaoCpu $null
    Executar-AcaoCpu 'Estado'
}

# Carregado com ". .\script.ps1" (testes): so define as funcoes.
if ($MyInvocation.InvocationName -eq '.') { return }

if ($Painel) {
    if ($PSBoundParameters.Count -ne 1) { throw 'Abra a interface usando somente -Painel.' }
    $ErrorActionPreference='Stop'
    Inicializar-PainelCpu
    [void]$script:TelaCpu.ShowDialog()
    exit 0
}

# Sem parametros => menu interativo. Com parametros => comportamento direto.
if ($PSBoundParameters.Count -eq 0) {
    Executar-Menu
    exit 0
}

try {
    switch ($Acao) {
        'Ajuda'  { Mostrar-Ajuda }
        'Status' {
            Mostrar-Status | Out-Null
            if ($Verificar) { Executar-VerificacaoOficial }
        }
        'Backup'    { [void](Fazer-Backup) }
        'Restaurar' { Restaurar-Backup }
        'Remover'   { Remover-Sobrescritas }
        'Definir' {
            if ($Perfil.Count -eq 0) {
                Escrever-Linha '  Falta o -Perfil. Exemplos: -Perfil padrao  |  -Perfil intel-bhi,ssbd' Red
                Escrever-Linha ''
                Listar-Perfis
                $script:CodigoSaida = 1
            } else {
                Definir-Perfil -Nomes $Perfil
            }
        }
        'Relatorio'      { Gerar-Relatorio }
        'InstalarModulo' { Instalar-Modulo }
    }
} catch {
    Escrever-Linha ("  ERRO inesperado: {0}" -f $_.Exception.Message) Red
    $script:CodigoSaida = 1
}
exit $script:CodigoSaida
