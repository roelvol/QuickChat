$ErrorActionPreference='Stop'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$null=New-Item -ItemType Directory -Force -Path "$PSScriptRoot\bin"
$source=(Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
& $compiler /nologo /target:winexe /warn:4 /warnaserror /optimize+ "/out:$PSScriptRoot\bin\QuickChat.exe" $source
if ($LASTEXITCODE -ne 0) {throw 'Quick Chat compilation failed'}
'Built QuickChat.exe'
