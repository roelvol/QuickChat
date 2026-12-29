param([switch]$StartAtLogin)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
$target=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'FullBright\QuickChat'
New-Item -ItemType Directory -Force -Path $target | Out-Null
Copy-Item "$root\bin\QuickChat.exe" "$target\QuickChat.exe" -Force
$shell=New-Object -ComObject WScript.Shell
$folders=@('Programs')
if ($StartAtLogin) {$folders+='Startup'}
foreach ($folder in $folders) {
    $link=$shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath($folder)) 'FullBright Quick Chat.lnk'))
    $link.TargetPath="$target\QuickChat.exe"
    if ($folder -eq 'Startup') {$link.Arguments='--tray'} else {$link.Arguments=''}
    $link.Save()
}
'Installed. Exit any running Quick Chat before launching FullBright Quick Chat from Start.'
