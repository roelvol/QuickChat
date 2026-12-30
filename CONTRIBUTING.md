# Contributing to Quick Chat

The primary interaction is Alt+Enter to show or hide a single ChatGPT window. Keep that shortcut fast, keep the page open and keep configuration in Settings.

## Development

On Windows x64, install the .NET 10 SDK, .NET 10 Desktop Runtime and WebView2 Evergreen Runtime. Run these commands from the repository root in PowerShell.

~~~powershell
.\tests\Test.ps1
.\tests\Test.ps1 -Probe
dotnet format whitespace .\src\QuickChat.csproj --verify-no-changes --no-restore
~~~

The first command publishes the app and runs offline checks after package restore. The optional probe connects to ChatGPT in a temporary profile, exercises focus and drafts, cycles the window 1,000 times and simulates browser recovery. It sends no message. Run `-Screenshots` to regenerate the README images from default settings. The test executable compiles the same partial windows with test helpers under `tests`. Production excludes those helpers.

- Keep native shortcut handling in `Shortcuts.cs` and `Peek.cs`. Browser navigation and paste protections live in `BrowserPolicy.cs` and `Composer.cs`.
- Update tests with each behavior change. For shortcut changes, check rapid taps, hold to peek, Escape, pinning and focus return. Use sample data and never attach browser storage or real conversations.
- Submit a focused pull request with the Windows and .NET versions tested. Include the manual checks and any remaining limitations.
- Send security concerns through [the security reporting process](SECURITY.md).

## Packaging

Build with `Build.ps1`, then run `installer\Package.ps1` with Inno Setup 6 installed. Only disposable GitHub runners run the silent install and uninstall test. The release tag must match the project version. The build job has read access. A separate publish job downloads only the workflow artifact, computes SHA-256 checksums and publishes both executables.

Contributions are distributed under the [MIT license](LICENSE).
