# Cenários de validação do WinUtil. Somente dados locais, sem rede ou elevação.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '..\WinUtil.ps1')
$tag='26.11.13'
$url='https://github.com/ChrisTitusTech/winutil/releases/download/'+$tag+'/winutil.ps1'
$arquivo=[pscustomobject]@{
    name='winutil.ps1'
    size=3
    digest='sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad'
    browser_download_url=$url
}
$pacote=[pscustomobject]@{tag_name=$tag;draft=$false;prerelease=$false;assets=@($arquivo)}
if (!(Get-WatchBitsAsset $pacote)) { throw 'WinUtil estável com SHA-256' }
if (!(Test-WatchBitsHash $arquivo ([Text.Encoding]::ASCII.GetBytes('abc')))) { throw 'SHA-256 conhecido' }
if (Test-WatchBitsHash $arquivo ([Text.Encoding]::ASCII.GetBytes('abd'))) { throw 'Conteúdo modificado' }
if (Test-WatchBitsHash $arquivo ([Text.Encoding]::ASCII.GetBytes('ab'))) { throw 'Download truncado' }
$pacote.prerelease=$true
if (Get-WatchBitsAsset $pacote) { throw 'Pré-lançamento' }
$pacote.prerelease=$false
$pacote.draft=$true
if (Get-WatchBitsAsset $pacote) { throw 'Rascunho' }
$pacote.draft=$false
$arquivo.browser_download_url=$url.Replace('github.com','github.com.example.org')
if (Get-WatchBitsAsset $pacote) { throw 'URL de terceiros' }
$arquivo.browser_download_url=$url
$arquivo.digest=$null
if (Get-WatchBitsAsset $pacote) { throw 'SHA-256 ausente' }
if (!(Test-WatchBitsRedirect 'https://release-assets.githubusercontent.com/file') -or
    (Test-WatchBitsRedirect 'https://example.org/file') -or
    (Test-WatchBitsRedirect 'http://release-assets.githubusercontent.com/file')) {
    throw 'Destino do redirecionamento'
}
Write-Host '9 cenários do WinUtil verificados.'
