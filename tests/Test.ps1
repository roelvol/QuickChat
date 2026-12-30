param([switch]$Probe,[switch]$Screenshots)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
dotnet build "$PSScriptRoot\QuickChat.Tests.csproj" -c Release --nologo
if($LASTEXITCODE){throw 'Test build failed'}
function Test-QuickChat {
    & "$PSScriptRoot\bin\Release\net10.0-windows\win-x64\QuickChat.Tests.exe" @args
    if($LASTEXITCODE){throw "QuickChat tests failed with code $LASTEXITCODE"}
}
Test-QuickChat
'Offline regression and security checks passed'
if($Probe){Test-QuickChat --probe; 'Isolated browser tests passed'}
if($Screenshots){Test-QuickChat --screenshots "$root\docs"}
