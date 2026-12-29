# FullBright Quick Chat

A Windows tray utility for a separate ChatGPT window. Alt+Enter or Alt+Space shows the chat. Press again to hide it without losing the conversation. Quick Chat opens chatgpt.com in Microsoft Edge app mode and uses the browser profile's sign-in. It is an independent utility and does not require an API key.

## Install on Windows

Use 64-bit Windows with Microsoft Edge, .NET Framework 4.8 and PowerShell. From the project folder run

~~~powershell
.\tests\Test.ps1
.\installer\Install.ps1 -Launch
~~~

The installer compiles the source, copies the utility to %LOCALAPPDATA%\FullBright\QuickChat and creates a per-user Start menu shortcut. The Launch switch starts it in the tray. To try it without installing, run Build.ps1 and then bin\QuickChat.exe. Quit a portable copy before installing.

- To launch silently at sign-in run `.\installer\Install.ps1 -StartAtLogin`. To remove the startup shortcut run the installer with -DisableStartup. The default preserves your choice.
- Right-click the tray icon and choose **Keyboard shortcuts** to change the two global shortcuts. Select Off for either one to release it. While registered, these keys take precedence over other Windows shortcuts.
- Launching the installed app again toggles the chat. Exiting from the tray reveals a hidden window and releases the shortcuts. Close the Edge window separately to end that session.
- Use **Open settings and logs folder** for settings.ini and QuickChat.log. The log records lifecycle events, errors and shortcut conflicts. It does not record chat text. One prior log is retained after rotation.

## Updates and recovery

Rerun the installer to stage a build and restart a running installed v0.3 instance. The previous binary is saved as QuickChat.previous.exe. If an update fails, exit the utility and copy the previous binary over QuickChat.exe, then relaunch. The v0.2 Git tag preserves the earlier source.

The launcher marks its Edge window so a restart can recover it. The initial match uses the window title, class and process. A slow sign-in, a changed title or competing Edge app windows can prevent identification. If no window is found after 25 seconds, check Edge before retrying. This utility does not automatically reopen closed chats after a Windows restart.

To uninstall, exit via the tray, remove FullBright Quick Chat.lnk from shell:Programs and shell:Startup if present, and remove the installed FullBright\QuickChat directory under LocalAppData. This removes settings and logs but leaves Edge data untouched.

## Development

Build.ps1 uses the .NET Framework C# compiler with warnings treated as errors. tests\Test.ps1 compiles and runs shortcut and title-matching checks without opening a browser. Executables, user settings and backups stay outside Git.
