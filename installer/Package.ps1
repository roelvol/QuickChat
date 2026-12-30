[CmdletBinding()]
param([switch]$TestInstall)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$compiler=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'
if(!(Test-Path -LiteralPath $compiler)){$compiler=(Get-Command ISCC.exe -ErrorAction Stop).Source}
& $compiler /Qp "$PSScriptRoot\QuickChat.iss"
if($LASTEXITCODE){throw 'Installer compilation failed'}
if(!$TestInstall){return}
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only run installation tests on disposable GitHub runners'}
$target=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'FullBright\QuickChat'
if(Test-Path $target){throw 'Expected an empty runner'}
function Invoke-SetupCheck([string]$path){
    $p=Start-Process -FilePath $path -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -WindowStyle Hidden -PassThru -Wait
    if($p.ExitCode){throw "Setup failed with exit code $($p.ExitCode)"}
}
Invoke-SetupCheck "$root\bin\QuickChat-Setup.exe"
if((Get-FileHash "$target\QuickChat.exe").Hash -ne (Get-FileHash "$root\bin\QuickChat.exe").Hash){throw 'Installed binary mismatch'}
Set-Content "$target\settings.ini" 'Primary=Alt+Space'
Set-Content "$target\window.json" '{"Preload":false,"CheckDaily":false}'
$token=[Guid]::NewGuid().ToString('N')
$ready=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,"Local\FullBright.QuickChat.Ready.$token")
try {
    $app=Start-Process -FilePath "$target\QuickChat.exe" -ArgumentList '--tray','--ready',$token -PassThru -WindowStyle Hidden
    if(!$ready.WaitOne(20000) -or $app.WaitForExit(3000)){throw 'Installed app failed the startup handshake'}
} finally {
    $ready.Dispose()
    if($app -and !$app.HasExited){$app.Kill(); $app.WaitForExit()}
}
Invoke-SetupCheck "$target\unins000.exe"
if((Test-Path "$target\QuickChat.exe") -or !(Test-Path "$target\settings.ini")){throw 'Uninstall failed to preserve settings or remove the app'}
'Installer round trip passed'
