[CmdletBinding()]
param([switch]$StartAtLogin,[switch]$DisableStartup,[switch]$Launch)
$ErrorActionPreference='Stop'
if($StartAtLogin -and $DisableStartup){throw 'Choose one startup option.'}
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
$target=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'FullBright\QuickChat'
$null=New-Item -ItemType Directory -Force -Path $target
$exe=Join-Path $target 'QuickChat.exe'
$staged=Join-Path $target 'QuickChat.new'
$previous=Join-Path $target 'QuickChat.previous.exe'
$source=Join-Path $root 'bin\QuickChat.exe'
$startup=Join-Path ([Environment]::GetFolderPath('Startup')) 'FullBright Quick Chat.lnk'
$program=Join-Path ([Environment]::GetFolderPath('Programs')) 'FullBright Quick Chat.lnk'
$shell=New-Object -ComObject WScript.Shell
foreach($path in @($startup,$program)){
    if((Test-Path -LiteralPath $path) -and $shell.CreateShortcut($path).TargetPath -ne $exe){throw "Unrelated shortcut at $path"}
}
Copy-Item -LiteralPath $source -Destination $staged -Force
if((Get-FileHash $source).Hash -ne (Get-FileHash $staged).Hash){throw 'Failed staging check'}
$running=Get-Process -Name QuickChat -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
if($running){
    if(-not ('FullBrightUpdate' -as [type])){
        Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class FullBrightUpdate {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
    public static bool CloseForUpgrade(int id){
        IntPtr w=FindWindow(null,"FullBright.QuickChat.Tray.v3");
        int pid; GetWindowThreadProcessId(w,out pid);
        return w!=IntPtr.Zero && pid==id && PostMessage(w,0x8002,IntPtr.Zero,IntPtr.Zero);
    }
}
"@
    }
    if(![FullBrightUpdate]::CloseForUpgrade($running.Id) -or !$running.WaitForExit(6000)){throw 'Exit Quick Chat from the tray, then retry.'}
}
try {
    if(Test-Path -LiteralPath $exe){[IO.File]::Replace($staged,$exe,$previous)}
    else {[IO.File]::Move($staged,$exe)}
    function Set-QuickChatLink($path,$arguments){
        $link=$shell.CreateShortcut($path)
        $link.TargetPath=$exe
        $link.WorkingDirectory=$target
        $link.Arguments=$arguments
        $link.Save()
    }
    Set-QuickChatLink $program ''
    if($StartAtLogin){Set-QuickChatLink $startup '--tray'}
    if($DisableStartup -and (Test-Path -LiteralPath $startup)){Remove-Item -LiteralPath $startup}
} finally {
    if(($running -or $Launch) -and (Test-Path -LiteralPath $exe)){
        Start-Process -FilePath $exe -ArgumentList '--tray' -WindowStyle Hidden
    }
}
"Installed $exe"
"Start at sign-in: $(Test-Path -LiteralPath $startup)"
