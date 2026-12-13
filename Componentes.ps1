#requires -Version 5.1
# Build only. No installer is launched.
[CmdletBinding()]
param([string]$SeteZip)

$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
Add-Type -AssemblyName System.IO.Compression.FileSystem
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$raiz=Join-Path $PSScriptRoot 'bin\deps32'
[void][IO.Directory]::CreateDirectory($raiz)
function Confirmar-Arquivo([string]$nome,[string]$sha){
    if((Get-FileHash -LiteralPath $nome -Algorithm SHA256).Hash -ne $sha){throw "SHA-256 invalido: $nome"}
}
function Obter-Componente([string]$nome,[string]$url,[string]$sha){
    if(!(Test-Path -LiteralPath $nome)){
        Write-Host "Downloading $nome"
        $temp="$nome.$([guid]::NewGuid().ToString('N')).tmp"
        try{
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $temp -TimeoutSec 90
            Confirmar-Arquivo $temp $sha
            Move-Item -LiteralPath $temp -Destination $nome
        }finally{if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}}
    }
    Confirmar-Arquivo $nome $sha
}
function Gravar-Recursos([string]$destino,[string[]]$arquivos){
    $saida=Join-Path $raiz ($destino+'.tmp')
    if(Test-Path -LiteralPath $saida){Remove-Item -LiteralPath $saida}
    $zip=[IO.Compression.ZipFile]::Open($saida,'Create')
    try{
        foreach($arquivo in $arquivos){
            $p=(Resolve-Path -LiteralPath $arquivo).Path
            $entry=$zip.CreateEntry([IO.Path]::GetFileName($p),'Optimal')
            $entry.LastWriteTime=[DateTimeOffset]::new(2026,2,14,0,0,0,[TimeSpan]::Zero)
            $out=$entry.Open()
            try{$dados=[IO.File]::ReadAllBytes($p);$out.Write($dados,0,$dados.Length)}finally{$out.Dispose()}
        }
    }finally{$zip.Dispose()}
    Move-Item -LiteralPath $saida -Destination (Join-Path $raiz $destino) -Force
}
Push-Location -LiteralPath $raiz
try{
    $lhm='https://raw.githubusercontent.com/LibreHardwareMonitor/LibreHardwareMonitor/v0.9.6'
    $smart='https://github.com/smartmontools/smartmontools/releases/download/RELEASE_7_5/smartmontools-7.5'
    $dotnet='https://raw.githubusercontent.com/dotnet/runtime/v10.0.3'
    Obter-Componente LHM.zip 'https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip' '086D9F1B5A99E643EDC2CFAAAC16051685B551E4C5AC0B32A57C58C0E529C001'
    Obter-Componente smartsetup.exe "$smart.win32-setup.exe" '896337FCC253220614CF8CDBD5CF2321C5AA326A37A04160A672A281E6104C70'
    Obter-Componente smartmontools-7.5.tar.gz "$smart.tar.gz" '690B83CA331378DA9EA0D9D61008C4B22DDE391387B9BBAD7F29387F2595F76E'
    Obter-Componente LHM-LICENSE.txt "$lhm/LICENSE" '1F256ECAD192880510E84AD60474EAB7589218784B9A50BC7CEEE34C2B91F1D5'
    Obter-Componente LHM-THIRD-PARTY-NOTICES.txt "$lhm/THIRD-PARTY-NOTICES.txt" 'A60D5EE62F4D700CAFF38566F42874D554B8B530437C72804FB28B958CFBDA9B'
    Obter-Componente dotnet-LICENSE.txt "$dotnet/LICENSE.TXT" 'CFC21F5E8BD655AE997EEC916138B707B1D290B83272C02A95C9F821B8C87310'
    Obter-Componente dotnet-THIRD-PARTY-NOTICES.txt "$dotnet/THIRD-PARTY-NOTICES.TXT" '66F1D4E44973185519BB4AA8A9718EB22FC7AF2CC532E3AE9CFC4C127EE7FC54'
    Obter-Componente PawnIO.Modules-0.1.6.zip 'https://codeload.github.com/namazso/PawnIO.Modules/zip/refs/tags/0.1.6' '665B2F7A028F8A317BC35CD6FBF64986115909239019FF2D30D19260D7DD0982'

    $dlls='LibreHardwareMonitorLib','System.Memory','System.Numerics.Vectors','System.Runtime.CompilerServices.Unsafe','System.Buffers'
    [void][IO.Directory]::CreateDirectory((Join-Path $raiz 'LHM'))
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $raiz 'LHM.zip'))
    try{
        foreach($dll in $dlls){
            [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("$dll.dll"),(Join-Path $raiz "LHM\$dll.dll"),$true)
        }
    }finally{$zip.Dispose()}
    if(!$SeteZip){$SeteZip=(Get-Command 7z.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source}
    if(!$SeteZip){$SeteZip=Join-Path $env:ProgramFiles '7-Zip\7z.exe'}
    if(!(Test-Path -LiteralPath $SeteZip)){throw 'Use -SeteZip with the absolute path to 7z.exe on the build PC.'}
    & $SeteZip x -y -osmart smartsetup.exe 'bin\smartctl.exe' 'doc\COPYING.txt' 'doc\AUTHORS.txt' | Out-Null
    if($LASTEXITCODE){throw '7-Zip extraction failed.'}
    Confirmar-Arquivo 'smart\bin\smartctl.exe' 'B5DB94E5082C042BE44994B7A4FA8F7B5C8E713B2AB1C9A560D8F7A7995EA27D'
    $binarios=@($dlls | ForEach-Object {"LHM\$_.dll"})+@('smart\bin\smartctl.exe')
    Gravar-Recursos 'Ferramentas.zip' $binarios
    Gravar-Recursos 'Licencas.zip' @('smart\doc\COPYING.txt','smart\doc\AUTHORS.txt','smartmontools-7.5.tar.gz','LHM-LICENSE.txt','LHM-THIRD-PARTY-NOTICES.txt','PawnIO.Modules-0.1.6.zip','dotnet-LICENSE.txt','dotnet-THIRD-PARTY-NOTICES.txt',(Join-Path $PSScriptRoot 'TERCEIROS.md'))
    Write-Host 'Verified smartctl 7.5 and LibreHardwareMonitorLib 0.9.6'
}finally{Pop-Location}
