$ErrorActionPreference='Stop'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force -Path "$PSScriptRoot\bin" | Out-Null
& $compiler /nologo /target:winexe /optimize+ "/out:$PSScriptRoot\bin\QuickChat.exe" "$PSScriptRoot\src\QuickChat.cs"
if ($LASTEXITCODE -ne 0) {throw 'Quick Chat compilation failed'}
'Built QuickChat.exe'
