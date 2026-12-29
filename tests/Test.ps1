$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root\Build.ps1"
$assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$root\bin\QuickChat.exe"))
function Assert-QuickChatResult($class,$method,$values,$expected) {
    $result=$assembly.GetType($class).GetMethod($method,[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,[object[]]$values)
    if($result -ne $expected){throw "Failed $method $values"}
}
Assert-QuickChatResult Preferences Valid @('Off','Off') $false
Assert-QuickChatResult Preferences Valid @('Alt+Enter','Alt+Enter') $false
Assert-QuickChatResult Preferences Valid @('Alt+Space','Alt+Enter') $true
Assert-QuickChatResult Preferences Valid @('Ctrl+Alt+Q','Off') $true
Assert-QuickChatResult Preferences Valid @('Unknown','Alt+Enter') $false
Assert-QuickChatResult Preferences Mods @('Alt+Enter') 16385
Assert-QuickChatResult Preferences Mods @('Ctrl+Shift+Space') 16390
Assert-QuickChatResult Preferences Key @('Alt+Enter') 13
Assert-QuickChatResult Preferences Key @('Alt+Space') 32
Assert-QuickChatResult QuickChat MatchesTitle @('ChatGPT') $true
Assert-QuickChatResult QuickChat MatchesTitle @('ChatGPT - Microsoft Edge') $false
Assert-QuickChatResult QuickChat MatchesTitle @('Other ChatGPT window') $false
'12 checks passed'
