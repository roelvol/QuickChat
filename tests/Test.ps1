param([switch]$Probe)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
function Test-QuickChat([string]$option){
    $p=Start-Process -FilePath "$root\bin\QuickChat.exe" -ArgumentList $option -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode -ne 0){throw "$option failed, code $($p.ExitCode)"}
}
Test-QuickChat '--self-test'
'46 checks passed'
if($Probe){Test-QuickChat '--probe';'Prompt editing and preview, compact and wide drafts, preview controls and isolated image paste passed'}
