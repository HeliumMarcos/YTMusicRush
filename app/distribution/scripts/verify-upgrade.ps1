param([string]$Candidate)
$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:RUNNER_OS -ne 'Windows'){throw 'Exclusivo da VM Windows descartável do GitHub Actions'}
$dir="$env:LOCALAPPDATA\Programs\YTMusicRush"
$exe="$dir\YTMusicRush.exe"
$data="$env:APPDATA\YTMusicRush"
$library="$data\library.json"
if ((Test-Path $data) -or (Test-Path $dir)){throw 'Perfil em uso'}
$dest="$env:RUNNER_TEMP\Músicas de teste"
New-Item -ItemType Directory -Path $dest,$data | Out-Null
$file="$dest\Preservar.mp3"
Set-Content $file 'Fixture'
$hash=(Get-FileHash $file).Hash
$ids=1..3|ForEach-Object {[guid]::NewGuid().ToString()}
$jobs=foreach($i in 0..2){
    @{id=$ids[$i];title="Faixa $i";url="https://youtu.be/abcdefghij$i";destination=$dest;status=@('paused','error','completed')[$i];filePath=$(if($i -eq 2){$file});audioFormat='mp3';quality=192}
}
@{version=3;settings=@{destination=$dest;quality=256;theme='light';autoPaste=$false;checkAppUpdates=$false;profiles=@(@{id=[guid]::NewGuid().ToString();name='Viagem';destination=$dest;quality=192})};pendingJobs=@($jobs[0],$jobs[1]);historyJobs=@($jobs[2]);jobOrder=$ids;media=@()}|ConvertTo-Json -Depth 10|Set-Content $library
function Get-SetupFile($v,$expected){
    $name="YTMusicRush-$v-win-x64-Setup.exe"
    $path="$env:RUNNER_TEMP\$name"
    curl.exe -fsSL --retry 3 "https://github.com/HeliumMarcos/YTMusicRush/releases/download/v$v/$name" -o $path
    if ($LASTEXITCODE -or (Get-FileHash $path).Hash -ne $expected){throw "SHA-256 inválido $v"}
    return $path
}
function Install-PackageVersion($path,$v){
    $p=Start-Process $path -ArgumentList '/S' -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(150000) -or $p.ExitCode -ne 0){throw "Instalador falhou $v"}
    $reg=(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\YTMusicRush').DisplayVersion
    $manifest=(Get-Item 'HKCU:\Software\Google\Chrome\NativeMessagingHosts\com.ytmusicrush.bridge').GetValue('')
    if (!(Get-Item $exe).VersionInfo.FileVersion.StartsWith($v) -or $reg -ne $v -or $manifest -ne "$dir\com.ytmusicrush.bridge.json" -or (Get-Content "$dir\ChromeExtension\manifest.json" -Raw|ConvertFrom-Json).version -ne $v){throw "Versão inconsistente $reg"}
    Write-Host "Instalação, registro e extensão OK $v"
}
function Wait-Desktop {
    for($i=0;$i -lt 45;$i++){
        $p=Get-Process YTMusicRush -ErrorAction SilentlyContinue | Where-Object MainWindowTitle -eq 'YTMusicRush' | Select-Object -First 1
        if ($p -and $p.Responding){Start-Sleep 2;return $p}
        Start-Sleep -Milliseconds 500
    }
    Get-Process YTMusicRush -ErrorAction SilentlyContinue | Format-List Id,MainWindowTitle,Path | Out-Host
    throw 'Janela indisponível'
}
function Assert-Bridge {
    Add-Type -AssemblyName UIAutomationClient
    $window=[System.Windows.Automation.AutomationElement]::FromHandle($after.MainWindowHandle)
    Write-Host "Classe da janela $($window.Current.ClassName)"
    if ($window.Current.ClassName -eq '#32770') {
        $window.FindAll([System.Windows.Automation.TreeScope]::Descendants,[System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object {Write-Host $_.Current.Name}
        throw 'Erro ao iniciar o desktop'
    }
    $info=[Diagnostics.ProcessStartInfo]::new("$dir\YTMusicRush.Bridge.exe","chrome-extension://fdjdjedbnfebocdbjfkpildhcmcobmjc/")
    $info.CreateNoWindow=$true
    $info.RedirectStandardOutput=$true
    $info.RedirectStandardInput=$true
    $client=[Diagnostics.Process]::Start($info)
    $body=[Text.Encoding]::UTF8.GetBytes((@{action='show';requestId=[guid]::NewGuid().ToString()}|ConvertTo-Json -Compress))
    $writer=[IO.BinaryWriter]::new($client.StandardInput.BaseStream)
    $writer.Write($body.Length)
    $writer.Write($body)
    $writer.Flush()
    if (!$client.WaitForExit(35000)){throw 'Timeout do conector'}
    $reader=[IO.BinaryReader]::new($client.StandardOutput.BaseStream)
    $reply=[Text.Encoding]::UTF8.GetString($reader.ReadBytes($reader.ReadInt32())) | ConvertFrom-Json
    if (!$reply.ok){throw "A janela não confirmou o pedido. $($reply.message)"}
    Write-Host "Conector → aplicativo OK. $($reply.message)"
}
function Assert-Library {
    $db=Get-Content $library -Raw|ConvertFrom-Json
    if ($db.settings.quality -ne 256 -or $db.settings.profiles[0].name -ne 'Viagem' -or $db.settings.destination -ne $dest -or $db.settings.theme -ne 'light' -or ($db.jobOrder -join ',') -ne ($ids -join ',') -or ($db.pendingJobs.status -join ',') -ne 'paused,error' -or $db.historyJobs[0].status -ne 'completed' -or (Get-FileHash $file).Hash -ne $hash){throw 'Dados alterados'}
    Write-Host 'Perfil, destino, ordem, pausa, falha, histórico e arquivo preservados'
}
$old=Get-SetupFile '1.3.14' '3bd33d317a308976fc732091a67f58084dfbbb857b45e4ca978b828ac5d1db3f'
$version='2.0.1'
$new=$Candidate
if (!$Candidate) {
    $version='2.0.0'
    $new=Get-SetupFile '2.0.0' '6d1313e7b671cc0466a7e5f961ba6cacc504c004bb237dfa04d04b6bfe7fe553'
    # The 2.0.0 renderer requires OpenGL 2.0. The hosted Windows VM only exposes 1.1.
    $archive="$env:RUNNER_TEMP\mesa.7z"
    curl.exe -fsSL --retry 3 'https://github.com/pal1000/mesa-dist-win/releases/download/26.3.2/mesa3d-26.3.2-release-msvc.7z' -o $archive
    if ($LASTEXITCODE -or (Get-FileHash $archive).Hash -ne 'c84f03ab5732298821e9d72c9d459f5301a1f1a98ce9a195f0e5fabfc8056d08'){throw 'SHA-256 Mesa'}
}
Install-PackageVersion $old '1.3.14'
Start-Process $exe -WindowStyle Hidden
$before=Wait-Desktop
if (!$Candidate) {
    7z e $archive 'x64/*.dll' "-o$dir" -aos
    if ($LASTEXITCODE -ne 0 -or !(Test-Path "$dir\opengl32.dll")){throw 'Mesa ausente'}
    Write-Host 'Suporte OpenGL de software somente na VM para 2.0.0'
}
Install-PackageVersion $new $version
if (!$before.HasExited){throw 'Processo antigo permanece aberto'}
Assert-Library
$after=Wait-Desktop
Assert-Bridge
if (!(Test-Path "$data\library.pre-rust.json")){throw 'Backup ausente'}
Write-Host "Reabertura automática OK $($before.Id) -> $($after.Id)"
if (!$after.CloseMainWindow() -or !$after.WaitForExit(20000)){throw 'Encerramento não confirmado'}
Assert-Library
Install-PackageVersion $old '1.3.14'
Start-Process $exe -WindowStyle Hidden
$back=Wait-Desktop
if (!$back.CloseMainWindow() -or !$back.WaitForExit(20000)){throw 'Falha ao encerrar após retorno'}
Assert-Library
Write-Host 'Retorno à 1.3.14 OK'
