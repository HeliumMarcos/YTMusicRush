param([switch]$BuildCompiler)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$manifest = Get-Content -LiteralPath (Join-Path $projectRoot 'app/distribution/tools/manifest.json') -Raw | ConvertFrom-Json
$toolsPath = Join-Path $projectRoot 'bin'
$cachePath = Join-Path $projectRoot 'work\tools'
New-Item -ItemType Directory -Path $toolsPath,$cachePath -Force | Out-Null
function Get-VerifiedFile([string]$Uri, [string]$Path, [string]$ExpectedHash) {
    if (Test-Path -LiteralPath $Path) { if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -eq $ExpectedHash) { return } }
    $download = $Path + '.download'
    Invoke-WebRequest -Uri $Uri -OutFile $download
    if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $ExpectedHash) { throw "SHA-256 divergente: $Uri" }
    Move-Item -LiteralPath $download -Destination $Path -Force
}
function Get-VerifiedCompilerArchive($Compiler, [string]$Path) {
    if ((Test-Path -LiteralPath $Path) -and (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -eq $Compiler.sha256) { return }
    $download = $Path + '.download'
    try {
        $pathOnMirror = ([uri]$Compiler.url).AbsolutePath
        $mirrors = @($Compiler.url, "https://netix.dl.sourceforge.net${pathOnMirror}?viasf=1", "https://pilotfiber.dl.sourceforge.net${pathOnMirror}?viasf=1")
        foreach ($uri in $mirrors) {
            & curl.exe --fail --location --silent --show-error --proto '=https' --proto-redir '=https' --max-time 90 --output $download $uri
            if ($LASTEXITCODE -eq 0 -and (Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -eq $Compiler.sha256) {
                Move-Item -LiteralPath $download -Destination $Path -Force
                return
            }
            Write-Warning "Espelho do NSIS indisponível ou com SHA-256 divergente: $uri"
        }
        throw 'Não foi possível obter o compilador do NSIS com o SHA-256 esperado.'
    }
    finally { if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download } }
}
Get-VerifiedFile $manifest.ytDlp.url (Join-Path $toolsPath 'yt-dlp.exe') $manifest.ytDlp.sha256
Get-VerifiedFile $manifest.node.url (Join-Path $toolsPath 'node.exe') $manifest.node.sha256
$ffmpegPath = Join-Path $toolsPath 'ffmpeg.exe'
$ffprobePath = Join-Path $toolsPath 'ffprobe.exe'
$hasFfmpeg = (Test-Path -LiteralPath $ffmpegPath) -and (Test-Path -LiteralPath $ffprobePath)
if ($hasFfmpeg) { $hasFfmpeg = (Get-FileHash -LiteralPath $ffmpegPath).Hash -eq $manifest.ffmpeg.ffmpegSha256 -and (Get-FileHash -LiteralPath $ffprobePath).Hash -eq $manifest.ffmpeg.ffprobeSha256 }
if (-not $hasFfmpeg) {
    $archive = Join-Path $cachePath ([IO.Path]::GetFileName(([uri]$manifest.ffmpeg.url).AbsolutePath))
    Get-VerifiedFile $manifest.ffmpeg.url $archive $manifest.ffmpeg.archiveSha256
    $extractPath = Join-Path $cachePath ("ffmpeg-$($manifest.ffmpeg.version)")
    Expand-Archive -LiteralPath $archive -DestinationPath $extractPath -Force
    $ffmpeg = Get-ChildItem -LiteralPath $extractPath -Filter ffmpeg.exe -Recurse -File | Select-Object -First 1
    $ffprobe = Get-ChildItem -LiteralPath $extractPath -Filter ffprobe.exe -Recurse -File | Select-Object -First 1
    if ((Get-FileHash -LiteralPath $ffmpeg.FullName).Hash -ne $manifest.ffmpeg.ffmpegSha256 -or (Get-FileHash -LiteralPath $ffprobe.FullName).Hash -ne $manifest.ffmpeg.ffprobeSha256) { throw 'Binários FFmpeg inesperados.' }
    Copy-Item -LiteralPath $ffmpeg.FullName -Destination $ffmpegPath
    Copy-Item -LiteralPath $ffprobe.FullName -Destination $ffprobePath
}
if ($BuildCompiler) {
    $archive = Join-Path $cachePath "nsis-$($manifest.nsis.version).zip"
    $compiler = Join-Path $cachePath "nsis-$($manifest.nsis.version)\makensis.exe"
    if (-not (Test-Path -LiteralPath $compiler)) {
        Get-VerifiedCompilerArchive $manifest.nsis $archive
        Expand-Archive -LiteralPath $archive -DestinationPath $cachePath -Force
        if (-not (Test-Path -LiteralPath $compiler)) { throw 'Falha ao extrair o compilador portátil.' }
    }
}
Write-Output 'Ferramentas verificadas com SHA-256.'
