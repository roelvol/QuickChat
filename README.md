# FullBright Quick Chat

A Windows companion for ChatGPT with a resizable WPF window and a WebView2 browser. Alt+Enter or Alt+Space shows the chat. Press again to hide it while keeping the page open. Quick Chat is an independent utility and does not require an API key.

[Changelog](CHANGELOG.md) · [Report a bug or suggest a feature](https://github.com/roelvol/QuickChat/issues/new/choose) · [Windows checks](https://github.com/roelvol/QuickChat/actions/workflows/windows.yml)

## Prompt library

Select text in a supported Windows app and use a shortcut below. Review or edit the resulting draft before choosing **Add to ChatGPT**. Quick Chat never sends the message for you.

| Default keys | Local prompt |
| --- | --- |
| Ctrl+Alt+R | Professional rewrite |
| Ctrl+Alt+E | Draft a reply |
| Ctrl+Alt+T | Translate to English |
| Ctrl+Alt+C | Review code |
| Ctrl+Alt+F | Fix grammar |

Open **More → Settings → Prompts** to create, edit, reorder, remove or reassign up to 32 prompts. Use `{text}` once to position a selection. Without it, the selection follows the instructions. Choose **Off** to free a shortcut, including combinations used for AltGr input on some keyboards.

Right-click selected text on the native ChatGPT page or in a draft preview to apply prompts. Other apps retain their own right-click menus. **More → Use a saved prompt** opens a blank preview. If an app doesn’t expose the selection, paste source text into the local prompt preview. Alternatively, copy text, press Ctrl+Alt+V, choose a prompt and click **Apply**.

In **Settings → Window**, choose an accent, theme and optional model ID. A model ID adds a model query parameter to new ChatGPT links. Support depends on ChatGPT and your account. Verify the model in ChatGPT, or leave this blank to use its default.

**Backup & updates** exports prompts in plain text, shortcut mappings, model and appearance preferences. Keep backups private. Import stages changes for review until you save. Sign-in data, chats, drafts, monitor position and Windows startup are excluded. The update button queries the latest public GitHub tags only when requested. It never installs code.

## Shortcuts and previews

| Default keys | Action |
| --- | --- |
| Alt+Enter or Alt+Space | Show or hide the current window |
| Ctrl+Alt+Q | Preview selected text from the focused app |
| Ctrl+Alt+S | Drag to capture a region. Escape cancels. |
| Ctrl+Alt+V | Preview clipboard text or an image |
| Ctrl+Alt+N | Open a fresh chat |
| Ctrl+Alt+P | Toggle always on top |
| Esc | Hide the native panel when it receives the key |

These productivity commands use the native window. **More → Settings** lets you change or release global shortcuts, enable sign-in launch, adjust opacity, switch fades on or off and choose whether the window follows the pointer across monitors. If a shortcut is unavailable, choose an unused combination.

Quick Chat reads the selection only on request, using the focused control's Windows accessibility support. It skips password fields. If the app does not expose a selection, copy it yourself and use the clipboard shortcut. Screenshots are taken only after you choose a rectangle. Preview limits are 100,000 characters, 16 megapixels and 8 MB of PNG data.

Edit the preview or choose **Rewrite**, **Summarise**, **Translate** (English by default) or **Explain**. The preview stays in memory. **Add to ChatGPT** places text in the composer and may immediately upload an image to ChatGPT. Review attachments there before sending. Quick Chat never presses Send. If a website change prevents insertion, check the chat before retrying and use Copy to paste manually. For an image with a caption, Copy copies the image alone.

## Using the window

- Drag the title bar to move, drag an edge to resize and use the pin to stay above other windows. The app remembers the position, size, pin and color preference.
- **+** starts a fresh chat. The sun or moon changes the window theme and browser color preference. ChatGPT's own appearance setting can override the page color.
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

GitHub Actions builds on main and pull requests, runs offline regression tests and retains the Windows executable for seven days. The browser test is optional because it contacts ChatGPT.

Run .\tests\Test.ps1 -Probe to also check composer availability, pinning, theming, hiding, restoring, compact and wide unsent drafts and an isolated image-paste receiver in a temporary WebView2 profile. This loads chatgpt.com without sending a message. The normal tests run offline after package restore.

Rerun the installer to stage a build and restart a running installed copy. If needed, exit via the tray, restore QuickChat.previous.exe as QuickChat.exe, and relaunch. The v0.4 tag preserves the first native version. The v0.3 tag preserves the Edge-only release. Edge mode relies on window title and process matching at launch, which can fail during sign-in or if the title changes.

To uninstall, exit via the tray and remove FullBright Quick Chat.lnk from shell:Programs and shell:Startup if present. Removing the installed FullBright\QuickChat directory under LocalAppData also deletes native sign-in data and local preferences. This leaves your normal Edge profile untouched.
