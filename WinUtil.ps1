# Windows PowerShell 5.1. Funções incorporadas ao executável e usadas também pelos cenários locais.
function Get-WatchBitsAsset($Release) {
    if ($Release.draft -isnot [bool] -or $Release.draft -or
        $Release.prerelease -isnot [bool] -or $Release.prerelease -or
        $Release.tag_name -cnotmatch '\Av?[0-9]+(?:\.[0-9]+){1,3}\z') { return }
    $files = @($Release.assets | Where-Object { $_.name -eq 'winutil.ps1' })
    if ($files.Count -ne 1) { return }
    $file = $files[0]
    $url = 'https://github.com/ChrisTitusTech/winutil/releases/download/' + $Release.tag_name + '/' + $file.name
    if ($file.browser_download_url -cne $url -or $file.size -lt 1 -or $file.size -gt 16MB -or
        $file.digest -notmatch '\Asha256:[a-f0-9]{64}\z') { return }
    return $file
}

function Test-WatchBitsRedirect([uri]$Uri) {
    return ($Uri.IsAbsoluteUri -and $Uri.Scheme -eq 'https' -and $Uri.IsDefaultPort -and !$Uri.UserInfo -and
        $Uri.Host -in 'release-assets.githubusercontent.com','objects.githubusercontent.com')
}

function Test-WatchBitsHash($Asset,[byte[]]$Bytes) {
    if ($Bytes.Length -ne $Asset.size) { return $false }
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $hash = [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-','')
        return ($Asset.digest -eq ('sha256:' + $hash))
    } finally { $sha.Dispose() }
}

function Read-WatchBitsDownload([uri]$Uri,[int]$Limit,[switch]$Asset) {
    for ($i=0; $i -lt 4; $i++) {
        $request = [Net.HttpWebRequest]::Create($Uri)
        $request.UserAgent = 'WatchBits-Windows/2.7.1'
        $request.Timeout = $request.ReadWriteTimeout = 15000
        $request.AllowAutoRedirect = $false
        $request.CachePolicy = [Net.Cache.RequestCachePolicy]::new([Net.Cache.RequestCacheLevel]::NoCacheNoStore)
        $response = $request.GetResponse()
        try {
            if ([int]$response.StatusCode -in 301,302,303,307,308) {
                $Uri = [uri]$response.Headers['Location']
                if (!$Asset -or !(Test-WatchBitsRedirect $Uri)) { throw [IO.InvalidDataException]::new() }
                continue
            }
            if ([int]$response.StatusCode -ne 200 -or $response.ContentLength -gt $Limit) {
                throw [IO.InvalidDataException]::new()
            }
            $source = $response.GetResponseStream()
            $data = [IO.MemoryStream]::new()
            try {
                $buffer = [byte[]]::new(16384)
                while (($n=$source.Read($buffer,0,$buffer.Length)) -gt 0) {
                    if ($data.Length + $n -gt $Limit) { throw [IO.InvalidDataException]::new() }
                    $data.Write($buffer,0,$n)
                }
                return ,$data.ToArray()
            } finally { $data.Dispose() }
        } finally { $response.Dispose() }
    }
    throw [IO.InvalidDataException]::new()
}

function Get-WatchBitsWinUtil([bool]$English) {
    $ErrorActionPreference = 'Stop'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    if ($English) { Write-Host 'Checking the latest stable WinUtil release on GitHub...' }
    else { Write-Host 'Consultando a versão estável mais recente do WinUtil no GitHub...' }
    $api = 'https://api.github.com/repos/ChrisTitusTech/winutil/releases/latest'
    $utf8 = [Text.UTF8Encoding]::new($false,$true)
    $release = $utf8.GetString((Read-WatchBitsDownload $api 2MB)) | ConvertFrom-Json
    $asset = Get-WatchBitsAsset $release
    if (!$asset) { throw [IO.InvalidDataException]::new() }
    Write-Host ('ChrisTitusTech/winutil  ' + $release.tag_name)
    $bytes = Read-WatchBitsDownload $asset.browser_download_url $asset.size -Asset
    if (!(Test-WatchBitsHash $asset $bytes)) { throw [IO.InvalidDataException]::new() }
    Write-Host ('SHA-256 OK  ' + $asset.digest.Substring(7))
    return $utf8.GetString($bytes).TrimStart([char]0xfeff)
}

function Start-WatchBitsWinUtil([bool]$English) {
    $host.UI.RawUI.WindowTitle = 'WatchBits  |  CTT WinUtil'
    try {
        $download = Get-WatchBitsWinUtil $English
    } catch [Net.WebException] {
        $errorWeb = $_.Exception
        if ($errorWeb.Response) {
            Write-Host ('GitHub HTTP ' + [int]$errorWeb.Response.StatusCode + '  ' + $errorWeb.Response.StatusDescription)
            $errorWeb.Response.Dispose()
            exit 14
        } else {
            if ($English) { Write-Host 'Check the network, proxy and outbound HTTPS for powershell.exe in Windows Firewall Control.' }
            else { Write-Host 'Confira a rede, o proxy e a saída HTTPS de powershell.exe no Windows Firewall Control.' }
        }
        Write-Host $errorWeb.Message
        exit 10
    } catch [IO.InvalidDataException] {
        if ($English) { Write-Host 'Invalid release, download or SHA-256. WinUtil was not started.' }
        else { Write-Host 'Versão, download ou SHA-256 inválido. O WinUtil não foi iniciado.' }
        exit 11
    } catch {
        Write-Host $_.Exception.Message
        [void](Read-Host $(if ($English) { 'Press Enter to close' } else { 'Pressione Enter para fechar' }))
        exit 12
    }
    try {
        # Mesma entrada interativa da versão estável oficial. Nenhum preset.
        & ([scriptblock]::Create($download))
    } catch {
        Write-Host $_.Exception.Message
        [void](Read-Host $(if ($English) { 'Press Enter to close' } else { 'Pressione Enter para fechar' }))
        exit 13
    }
}
