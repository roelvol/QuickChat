<div align="center">
  <img src="docs/icon.png" width="72" alt="">
  <h1>Quick Chat</h1>
  <p>Press <kbd>Alt</kbd> + <kbd>Enter</kbd> to open ChatGPT. Press it again to hide it.</p>

[Windows installer](https://github.com/roelvol/QuickChat/releases/latest/download/QuickChat-Setup.exe) · [Standalone executable](https://github.com/roelvol/QuickChat/releases/latest/download/QuickChat.exe) · [Release notes](CHANGELOG.md)

[![Windows checks](https://github.com/roelvol/QuickChat/actions/workflows/windows.yml/badge.svg)](https://github.com/roelvol/QuickChat/actions/workflows/windows.yml) [![License](https://img.shields.io/badge/license-MIT-14624d)](LICENSE)
</div>

Quick Chat is an independent, open-source Windows utility. It keeps ChatGPT in a small resizable window and uses your ChatGPT account. No API key is required.

## Get started

1. On Windows x64, make sure you have the [.NET 10 Desktop Runtime for x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and [WebView2 Evergreen Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/).
2. Save drafts and exit any old copy from its tray menu. Run **QuickChat-Setup.exe** from [GitHub Releases](https://github.com/roelvol/QuickChat/releases/latest). Setup installs for your account. Alternatively, run **QuickChat.exe** directly.
3. Press **Alt+Space**, sign in to ChatGPT and start typing. Use **⋯ → Settings** or the tray menu to change shortcuts. Enable **Window → Start in the tray** to launch at sign-in.

The executables are unsigned. Compare `Get-FileHash .\QuickChat-Setup.exe -Algorithm SHA256` with the matching line in **SHA256SUMS.txt** on the same release. See [Security](SECURITY.md) for what that check covers.

<p align="center">
  <img src="docs/shortcuts.png" width="48%" alt="Global shortcut settings">
  <img src="docs/window.png" width="48%" alt="Window appearance and startup settings">
</p>

## Tap or hold

Tap Alt+Space to toggle the native window. Hold both keys for 350 ms or more to peek from a hidden window, then release either key to hide it. Holding while the window is already open keeps it open.

The native window hides when focus moves to another application unless pinned. Open **⋯ → Settings** or right-click the tray icon. In **Settings → Window**, you can switch off automatic hiding, peeking, preloading or conversation restore individually. The Edge fallback keeps its regular toggle behavior.

On opening, Quick Chat tries to focus the ChatGPT composer while leaving dialogs and other text fields alone. Each display has its own saved window size and position. Windows display identifiers can change when docking or rearranging screens.

After resume, unlock or display changes, Quick Chat refreshes its shortcuts and retries temporary conflicts. After a browser or renderer exit it tries to reopen ChatGPT once per minute at most. A crash can lose unsent drafts. Use **⋯ → Reload ChatGPT** if recovery fails.

At tray startup the native window can load ChatGPT in the background. After 8 seconds hidden, Quick Chat asks WebView2 to lower memory use and tries to suspend an empty home page until you reopen it. Conversation pages stay awake. Preloading uses more resources up front than leaving the browser closed.

When restore is enabled, Quick Chat saves the path of a normal ChatGPT conversation locally in window.json, excluding query parameters and fragments. The path can identify the conversation. Disabling restore clears it. New Chat clears the previous path. Restore needs an accessible conversation and a signed-in profile. It does not save unsent drafts or recover a conversation from an older app version that never saved a path.

## Prompt library

Select text in a supported Windows app and use a shortcut below. The shortcut appends your prompt and selection directly to the ChatGPT message box. Edit the draft there and press Send yourself.

| Default keys | Local prompt |
| --- | --- |
| Ctrl+Alt+R | Professional rewrite |
| Ctrl+Alt+E | Draft a reply |
| Ctrl+Alt+T | Translate to English |
| Ctrl+Alt+C | Review code |
| Ctrl+Alt+F | Fix grammar |

Open **Settings → Prompts** to create, edit, reorder, remove or reassign up to 32 prompts. Use `{text}` once to position a selection. Without it, the selection follows the instructions. Choose **Off** to free a shortcut, including combinations used for AltGr input on some keyboards.

Right-click selected text on the native ChatGPT page to paste it or apply a prompt. **More → Insert prompt** inserts a saved instruction. If a Windows app doesn’t expose the selection, Quick Chat focuses the composer with the instruction ready. Paste the missing text there with Ctrl+V. Quick Chat reads the clipboard only when you use the clipboard command.

In **Settings → Window**, choose an accent, theme and optional model ID. A model ID adds a model query parameter to new ChatGPT links. Support depends on ChatGPT and your account. Verify the model in ChatGPT, or leave this blank to use its default.

**Updates & backup** exports prompts in plain text, shortcut mappings, model and appearance preferences. Keep backups private. Import stages changes for review until you save. Sign-in data, chats, drafts, monitor position and Windows startup are excluded. Turn on **Check GitHub daily and notify me** for optional background checks while the installed app is running. This sends a release request to GitHub with the app version. Installation always requires confirmation. Select **Check for updates** to check stable GitHub releases. If a newer compatible build is available, **Install and restart** downloads and replaces the installed executable. Save any drafts first. The updater checks the release URL, size, GitHub asset SHA-256 digest and product version, then saves the previous executable. If the replacement fails to start, misses the 20-second tray readiness deadline or exits within the next three seconds, the updater attempts to restore and restart the previous version. The check covers tray startup and does not require ChatGPT to be online. The digest comes from the same GitHub release and is not an independent code signature.

## Shortcuts

Focus a shortcut field in Settings and press Alt or Ctrl+Alt with a letter. The field also accepts Alt+Space, Ctrl+Alt+Space and Ctrl+Shift+Space. Conflicts with Quick Chat and registered global shortcuts appear before saving. Use the list if another program intercepts your keypress. Find preload, restore and model preferences under **Window → Advanced**.

For two-key shortcuts, try Alt+Q for selection, Alt+X for capture, Alt+V for clipboard, Alt+N for new chat and Alt+P for pinning. Choose them in **Settings → Shortcuts**. Global shortcuts can override app menu keys.

| Default keys | Action |
| --- | --- |
| Alt+Space | Show or hide the current window |
| Ctrl+Alt+Q | Paste selected text from the focused app |
| Ctrl+Alt+S | Drag to capture a region. Escape cancels. |
| Ctrl+Alt+V | Paste clipboard text or an image |
| Ctrl+Alt+N | Open a fresh chat |
| Ctrl+Alt+P | Toggle always on top |
| Esc | Hide the native panel when it receives the key |

These productivity commands use the native window. **Settings** lets you change or release global shortcuts, enable sign-in launch, adjust opacity, switch fades on or off and choose whether the window follows the pointer across monitors. If a shortcut is unavailable, choose an unused combination.

Quick Chat reads the selection only on request, using the focused control's Windows accessibility support. It skips password fields. If the app does not expose a selection, copy it yourself and use the clipboard shortcut. Screenshots are taken only after you choose a rectangle. Capture limits are 100,000 characters, 16 megapixels and 8 MB of PNG data.

**Direct paste shares content with ChatGPT.** Selected text and prompts go straight into the composer. Images can upload immediately after you finish selecting a region or use the clipboard shortcut. Press Escape before releasing the mouse to cancel a capture. Quick Chat never presses Send. Check the composer and attachments before retrying a failed paste.

## Using the window

- Drag the title bar to move, drag an edge to resize and use the pin to stay above other windows. The app remembers the position, size, pin and color preference.
- **+** starts a fresh chat. The theme option under **More** changes the window theme and browser color preference. ChatGPT's own appearance setting can override the page color.
- **×** hides the panel. Escape also hides it when the window receives the key. Right-click the tray icon for shortcut preferences or to exit.
- **More → Use my Edge window** switches to the older Edge app window. Use **Use native window** in the tray menu to switch back. Launch arguments --native and --edge also select these modes.

The native window uses a separate local WebView2 profile. Sign in directly there if needed. No cookies are copied from Edge. If your sign-in provider does not support embedded browsers, use Edge mode. Switching modes does not transfer conversations or unsent drafts. Hiding keeps the window alive, but exiting or updating closes the native page. Finish drafts before quitting.

## Build and install

Use Windows x64, the .NET 10 SDK or newer with .NET 10 Desktop Runtime, Microsoft Edge WebView2 Evergreen Runtime and PowerShell. Edge is needed for the alternative window. The build downloads Microsoft's WebView2 SDK from NuGet.

~~~powershell
.\tests\Test.ps1
.\installer\Install.ps1 -Launch
~~~

The installer publishes a framework-dependent executable, installs under %LOCALAPPDATA%\FullBright\QuickChat and adds a Start menu shortcut. Launch starts it in the tray. To try it without installing run Build.ps1 and then bin\QuickChat.exe. Quit any portable copy before installing.

- Run .\installer\Install.ps1 -StartAtLogin to start silently at sign-in. Use -DisableStartup to remove that shortcut. Neither switch changes your other settings. Omitting both preserves your choice.
- Right-click the tray icon and choose **Settings** to change the global shortcuts. Toggle chat requires a shortcut.
- **Open settings and logs folder** opens the local folder containing settings.ini, workflows.json, window.json, QuickChat.log and the private WebView2 browser profile. Do not share that folder. The app log records lifecycle events, error types and shortcut conflicts. It does not record chat text.

## Recovery and removal

In-app updates protect the executable. They cannot recover an unsent draft. If automatic recovery fails, exit Quick Chat and copy `QuickChat.previous.exe` over `QuickChat.exe` in `%LOCALAPPDATA%\FullBright\QuickChat` if available, or rerun a known good installer.

To uninstall, exit from the tray, open **Windows Settings → Apps → Installed apps** and remove **FullBright Quick Chat**. The uninstaller preserves your preferences and private WebView2 profile. To erase them too, inspect the folder above and remove the remaining Quick Chat data after uninstalling. Standalone and source builds have no installer registration. For those, remove the executable and any FullBright Quick Chat shortcuts in `shell:Programs` and `shell:Startup` after quitting.

## Project

[Contributing and tests](CONTRIBUTING.md) · [Security policy](SECURITY.md) · [Report an issue](https://github.com/roelvol/QuickChat/issues/new/choose) · [MIT license](LICENSE)
