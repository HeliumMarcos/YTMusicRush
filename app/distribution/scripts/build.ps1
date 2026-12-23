param([switch]$Installer,[switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$Runtime = 'win-x64'
if (Test-Path "$projectRoot\work\tools\cargo\bin\cargo.exe") {
    $env:CARGO_HOME = "$projectRoot\work\tools\cargo"
    $env:RUSTUP_HOME = "$projectRoot\work\tools\rustup"
    $env:Path = "$env:CARGO_HOME\bin;$env:Path"
}
Push-Location $projectRoot
try {
    $manifest = 'app/rust/Cargo.toml'
    $metadata = cargo metadata --format-version 1 --locked --filter-platform x86_64-pc-windows-msvc --manifest-path $manifest | ConvertFrom-Json -AsHashtable -Depth 100
    if ($LASTEXITCODE) { throw 'Falha na leitura de Cargo.lock.' }
    $appVersion = ($metadata.packages | Where-Object { $_.name -eq 'ytmusicrush' }).version
    if (-not $SkipTests) {
        cargo test --locked --release --manifest-path $manifest
        if ($LASTEXITCODE) { throw 'Falha nos testes Rust.' }
        $nodePath = Join-Path $projectRoot 'bin\node.exe'; if (-not (Test-Path -LiteralPath $nodePath)) { $nodePath = 'node' }
        & $nodePath --test app/extensions/tests/messages.test.mjs app/extensions/tests/diagnostics.test.mjs app/extensions/tests/local-updates.test.mjs; if ($LASTEXITCODE -ne 0) { throw 'Os testes da extensão falharam.' }
    }
    cargo build --release --locked --manifest-path $manifest
    if ($LASTEXITCODE) { throw 'Falha na compilação Rust.' }
    $publishPath = Join-Path $projectRoot "artifacts\publish\rust-$appVersion"
    New-Item -ItemType Directory -Path $publishPath -Force | Out-Null
    Copy-Item app/rust/target/release/desktop.exe "$publishPath\YTMusicRush.exe" -Force
    Copy-Item app/rust/target/release/bridge.exe "$publishPath\YTMusicRush.Bridge.exe" -Force
    $notices = [Text.StringBuilder]::new()
    foreach ($pkg in ($metadata.packages | Sort-Object name,version)) {
        [void]$notices.AppendLine("==== $($pkg.name) $($pkg.version) • $($pkg.license) • $($pkg.repository) ====")
        Get-ChildItem -LiteralPath (Split-Path $pkg.manifest_path) -File | Where-Object Name -Match '^(LICENSE|COPYING|NOTICE|UNLICENSE)' | ForEach-Object {
            [void]$notices.AppendLine([IO.File]::ReadAllText($_.FullName))
        }
    }
    if ($Runtime -eq 'win-x64') {
        & (Join-Path $PSScriptRoot 'restore-tools.ps1') -BuildCompiler:$Installer
        if (-not $SkipTests) {
            cargo test --locked --release --manifest-path $manifest --bin desktop offline_media -- --ignored
            if ($LASTEXITCODE) { throw 'Falha na validação de áudio.' }
        }
        $destinationTools = Join-Path $publishPath 'tools'
        New-Item -ItemType Directory -Path $destinationTools -Force | Out-Null
        foreach ($name in @('yt-dlp.exe','ffmpeg.exe','ffprobe.exe','node.exe')) { Copy-Item -LiteralPath (Join-Path $projectRoot ('bin\' + $name)) -Destination (Join-Path $destinationTools $name) -Force }
    }
    $licensePath = Join-Path $publishPath 'licenses'; New-Item -ItemType Directory -Path $licensePath -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $projectRoot 'app/LICENSE') -Destination (Join-Path $licensePath 'YTMusicRush-LICENSE.txt') -Force
    [IO.File]::WriteAllText((Join-Path $licensePath "RUST-NOTICES.txt"), $notices.ToString())
    Copy-Item -Path (Join-Path $projectRoot 'app/distribution/licenses/*') -Exclude 'AVALONIA*','DOTNET*','HARFBUZZ*','INTER-*','SKIASHARP*' -Destination $licensePath -Force
    Copy-Item -LiteralPath (Join-Path $projectRoot 'app/distribution/tools/manifest.json') -Destination (Join-Path $licensePath 'tools-manifest.json') -Force
    $extensionPath = Join-Path $publishPath 'ChromeExtension'
    New-Item -ItemType Directory -Path $extensionPath -Force | Out-Null
    Copy-Item -Path (Join-Path $projectRoot 'app/extensions/chrome/*') -Exclude '*.pem','*.key','*.crx' -Destination $extensionPath -Force
    Copy-Item -LiteralPath (Join-Path $projectRoot 'app/extensions/com.ytmusicrush.bridge.json') -Destination $publishPath -Force
    $extensionManifestPath = Join-Path $extensionPath 'manifest.json'
    $extensionManifest = Get-Content -LiteralPath $extensionManifestPath -Raw | ConvertFrom-Json
    $sourceExtensionVersion = $extensionManifest.version
    $extensionManifest.version = $appVersion
    [IO.File]::WriteAllText($extensionManifestPath, ($extensionManifest | ConvertTo-Json -Depth 10), [Text.UTF8Encoding]::new($false))
    $optionsHtml = Join-Path $extensionPath 'options.html'
    [IO.File]::WriteAllText($optionsHtml, [IO.File]::ReadAllText($optionsHtml).Replace($sourceExtensionVersion, $appVersion), [Text.UTF8Encoding]::new($false))
    $publicHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Convert]::FromBase64String($extensionManifest.key))).ToLowerInvariant()
    $extensionId = ($publicHash.Substring(0,32).ToCharArray() | ForEach-Object { [char](97 + [Convert]::ToInt32([string]$_,16)) }) -join ''
    $hostManifest = Get-Content -LiteralPath (Join-Path $publishPath 'com.ytmusicrush.bridge.json') -Raw | ConvertFrom-Json
    if ($hostManifest.allowed_origins -notcontains "chrome-extension://$extensionId/" -or ($Runtime -eq 'win-x64' -and -not (Test-Path -LiteralPath (Join-Path $publishPath $hostManifest.path)))) {
        throw 'O conector empacotado não corresponde à extensão.'
    }
    $updateState = @{schema=1;extensionId=$extensionId;version=$appVersion} | ConvertTo-Json
    [IO.File]::WriteAllText((Join-Path $extensionPath 'update-state.json'), $updateState, [Text.UTF8Encoding]::new($false))
    $releasePath = Join-Path $projectRoot 'artifacts\release'; New-Item -ItemType Directory -Path $releasePath -Force | Out-Null
    $extensionZip = Join-Path $releasePath "YTMusicRush-$appVersion-Chrome.zip"
    Compress-Archive -Path (Join-Path $extensionPath '*') -DestinationPath $extensionZip -Force
    if ($Installer) {
        if ($Runtime -ne 'win-x64') { throw 'O instalador desta entrega é Windows x64.' }
        $toolManifest = Get-Content -LiteralPath (Join-Path $projectRoot 'app/distribution/tools/manifest.json') -Raw | ConvertFrom-Json
        $compiler = Join-Path $projectRoot "work\tools\nsis-$($toolManifest.nsis.version)\makensis.exe"
        New-Item -ItemType Directory -Path (Join-Path $projectRoot 'artifacts\release') -Force | Out-Null
        & $compiler /V2 /INPUTCHARSET UTF8 ('/DAPP_VERSION=' + $appVersion) ('/DPUBLISH_DIR=' + $publishPath) ('/DPROJECT_DIR=' + $projectRoot) (Join-Path $projectRoot 'app/distribution/installer/YTMusicRush.nsi')
        if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o instalador.' }
        $releasePath = Join-Path $projectRoot 'artifacts\release'
        $installerFile = Join-Path $releasePath "YTMusicRush-$appVersion-win-x64-Setup.exe"
        $hash = (Get-FileHash -LiteralPath $installerFile -Algorithm SHA256).Hash.ToLowerInvariant()
        $extensionHash = (Get-FileHash -LiteralPath $extensionZip -Algorithm SHA256).Hash.ToLowerInvariant()
        [IO.File]::WriteAllText((Join-Path $releasePath 'SHA256SUMS.txt'), ($hash + "  YTMusicRush-$appVersion-win-x64-Setup.exe" + [Environment]::NewLine + $extensionHash + "  YTMusicRush-$appVersion-Chrome.zip" + [Environment]::NewLine))
        Write-Output "Instalador: $installerFile"
    }
} finally { Pop-Location }
