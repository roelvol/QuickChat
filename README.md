# FullBright Quick Chat

A Windows companion for ChatGPT with a resizable WPF window and a WebView2 browser. Alt+Enter or Alt+Space shows the chat. Press again to hide it while keeping the page open. Quick Chat is an independent utility and does not require an API key.

[Changelog](CHANGELOG.md) · [Report a bug or suggest a feature](https://github.com/roelvol/QuickChat/issues/new/choose) · [Windows checks](https://github.com/roelvol/QuickChat/actions/workflows/windows.yml)

## Tap or hold

Tap Alt+Enter to toggle the native window. Hold both keys for 350 ms or more to peek from a hidden window, then release either key to hide it. Holding while the window is already open keeps it open. Alt+Space remains an ordinary toggle.

The native window hides when focus moves to another application unless pinned. Open **⋯ → Settings** or right-click the tray icon. In **Settings → Window**, you can switch off automatic hiding, peeking, preloading or conversation restore individually. The Edge fallback keeps its regular toggle behavior.

On opening, Quick Chat tries to focus the ChatGPT composer while leaving dialogs and other text fields alone. Each display has its own saved window size and position. Windows display identifiers can change when docking or rearranging screens.

After resume, unlock or display changes, Quick Chat refreshes its shortcuts and retries temporary conflicts. After a browser or renderer exit it tries to reopen ChatGPT once per minute at most. A crash can lose unsent drafts. Use **⋯ → Reload ChatGPT** if recovery fails.

At tray startup the native window can load ChatGPT in the background. After 12 seconds hidden, Quick Chat asks WebView2 to lower memory use and tries to suspend an empty home page until you reopen it. Conversation pages stay awake. Preloading uses more resources up front than leaving the browser closed.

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

**Updates & backup** exports prompts in plain text, shortcut mappings, model and appearance preferences. Keep backups private. Import stages changes for review until you save. Sign-in data, chats, drafts, monitor position and Windows startup are excluded. Turn on **Check GitHub daily and notify me** for optional background checks while the installed app is running. This sends a release request to GitHub with the app version. Installation always requires confirmation. Select **Check for updates** to check stable GitHub releases. If a newer compatible build is available, **Install and restart** downloads and replaces the installed executable. Save any drafts first. The updater checks the release URL, size, GitHub asset SHA-256 digest and product version, then keeps the previous executable for manual recovery. The digest comes from the same GitHub release and is not an independent code signature.

## Shortcuts

| Default keys | Action |
| --- | --- |
| Alt+Enter or Alt+Space | Show or hide the current window |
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
- Right-click the tray icon and choose **Settings** to change the global shortcuts. Keep at least one active toggle.
- **Open settings and logs folder** opens the local folder containing settings.ini, workflows.json, window.json, QuickChat.log and the private WebView2 browser profile. Do not share that folder. The app log records lifecycle events, error types and shortcut conflicts. It does not record chat text.

## Testing and recovery

Version tags matching the project version publish a Windows executable to [GitHub Releases](https://github.com/roelvol/QuickChat/releases) after testing. GitHub Actions builds on main and pull requests, runs offline regression tests and retains the Windows executable for seven days. The browser test is optional because it contacts ChatGPT.

Run .\tests\Test.ps1 -Probe to also check off-screen preloading, generated PNG clipboard data, composer focus, suspension, browser recovery, pinning, theming, hiding, restoring, compact and wide unsent drafts and an isolated image-paste receiver in a temporary WebView2 profile. This loads chatgpt.com without sending a message. The normal tests run offline after package restore.

Rerun the installer to stage a build and restart a running installed copy. If needed, exit via the tray, restore QuickChat.previous.exe as QuickChat.exe, and relaunch. The v0.4 tag preserves the first native version. The v0.3 tag preserves the Edge-only release. Edge mode relies on window title and process matching at launch, which can fail during sign-in or if the title changes.

To uninstall, exit via the tray and remove FullBright Quick Chat.lnk from shell:Programs and shell:Startup if present. Removing the installed FullBright\QuickChat directory under LocalAppData also deletes native sign-in data and local preferences. This leaves your normal Edge profile untouched.
