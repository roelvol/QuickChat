param([switch]$Probe)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
function Test-QuickChat([string]$option){
    $p=Start-Process -FilePath "$root\bin\QuickChat.exe" -ArgumentList $option -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode -ne 0){throw "$option failed, code $($p.ExitCode)"}
}
Test-QuickChat '--self-test'
'Offline regression and security checks passed'
if($Probe){Test-QuickChat '--probe';'Composer focus, suspension, browser recovery, direct prompt, draft preservation, cancellation, wide editor and isolated image paste passed'}
