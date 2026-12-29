# FullBright Quick Chat

A Windows tray utility for opening ChatGPT in a separate Microsoft Edge app window. It uses the Edge sign-in session. It does not need an API key.

## Run and build

Exit any running Quick Chat from the tray before starting another copy. Run bin\QuickChat.exe to open a chat or pass --tray to start silently. Alt+Enter and Alt+Space toggle the same window. These shortcuts override their usual actions while registered. Exit from the tray to release them.

Run .\Build.ps1 in PowerShell to compile src\QuickChat.cs using the Windows .NET Framework compiler. The build does not install or launch anything.

## Optional per-user installation

Run .\installer\Install.ps1 for a Start menu shortcut and a copy under LocalAppData\FullBright\QuickChat. Add -StartAtLogin to also create a Startup shortcut. To undo, exit Quick Chat and remove the FullBright Quick Chat shortcuts and installed copy. Keep this project folder.

## Versions

- v0.2 adds Alt+Enter and show/hide behavior to preserve a conversation.
- v0.1 opens a new Edge window with Alt+Space.

The backups folder contains both source and executable snapshots. The assets and settings folders are reserved for future customization. Current shortcuts are defined in the source.
