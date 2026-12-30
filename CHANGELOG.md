# Changelog

## [1.1.0](https://github.com/roelvol/QuickChat/compare/v1.0.0...v1.1.0)

- Tap Alt+Space to toggle or hold to peek. Retire Alt+Enter and migrate existing shortcut settings and backups.
- Record shortcuts in Settings and see conflicts before saving. Support Alt with any letter.
- Choose Small, Medium or Large in the redesigned settings window. Find preload, chat restore and model options under Advanced.
- Defer update networking until needed, signal tray readiness before preload and request lower browser memory use after eight seconds hidden.

## [1.0.0](https://github.com/roelvol/QuickChat/compare/v0.9.0...v1.0.0)

- Install per user with QuickChat-Setup.exe and remove the app from Windows settings. Keep preferences and the isolated browser profile on uninstall.
- Roll back in-app updates when the replacement fails to start or exits during the startup check.
- Add a multi-resolution icon, better shortcut descriptions, clearer tab selection and shorter fade reversals.
- Reduce redundant browser work and allow empty model-specific home pages to suspend.
- Move the test runner out of QuickChat.exe, exercise 1,000 visibility transitions and test setup on a disposable Windows runner.
- Publish checksums with the unsigned binaries and add the MIT license, contribution guide and security policy.

## [0.9.0](https://github.com/roelvol/QuickChat/compare/v0.8.0...v0.9.0) — Security & Architecture

- Cancel pending pastes when the chat changes and reject stale shortcut messages.
- Check PNG dimensions before decoding and validate settings files and imports.
- Report failed settings saves and roll back changes to shortcuts, prompts and startup.
- Verify the update worker through launch and check its copy before replacement.
- Separate browser policy, Edge management, settings storage and release metadata. Enable recommended .NET analyzer rules and add security regression tests.

## [0.8.0](https://github.com/roelvol/QuickChat/compare/v0.7.0...v0.8.0)

- Focus the ChatGPT input on opening and protect other text fields and dialogs.
- Remember window size and position per display, with scaling and work area bounds.
- Retry shortcuts after wake, unlock, display changes and temporary conflicts.
- Recreate the browser after process failure with a cooldown to prevent repeated reloads.
- Request suspension for an idle, empty home page. Slim the title bar and shorten the hide transition.

## [0.7.0](https://github.com/roelvol/QuickChat/compare/v0.6.2...v0.7.0)

- Handle rapid Alt+Enter presses and reverse in-progress fades from their current opacity.
- Skip the Edge window scan during normal native startup and reuse one idle timer to request lower WebView2 memory use after 12 seconds hidden.
- Keep the window inside the monitor work area using native pixel coordinates after moving between displays.
- Preserve the saved conversation during initial redirects and temporary chat navigation. Skip unchanged placement writes.
- Move Settings to the ⋯ menu and offer daily GitHub release notifications under Updates & backup. Installation stays manual.

## [0.6.2](https://github.com/roelvol/QuickChat/compare/v0.6.1...v0.6.2)

- Added tap or hold for Alt+Enter, auto-hide when unpinned, off-screen preloading and last conversation restore.
- Improved handling of multiple accessibility selection ranges and PNG clipboard formats.
- Requested reduced browser memory use after 30 seconds hidden.
- Added user-initiated installation from GitHub Releases and a tested Windows release workflow.

## [0.6.1](https://github.com/roelvol/QuickChat/compare/v0.6...v0.6.1)

- Removed the separate review form. Shortcuts now put content in the ChatGPT composer without pressing Send. Images may begin uploading immediately.
- Preserved existing drafts and added a brief readiness wait for a newly opened window.
- Reduced the title bar and moved shortcut preferences into a compact settings dialog.

## [0.6](https://github.com/roelvol/QuickChat/compare/v0.5...v0.6)

- Added a local library for 32 prompts, five default selection shortcuts, and right-click actions in native chat and draft text.
- Added four accent colors, a preferred model link for new native chats, and JSON settings import and export.
- Added an on-demand version check against the public GitHub tags.
- Added Windows builds, regression checks and issue forms.

## 0.5

- Added local text and screenshot previews, configurable shortcuts, settings, opacity, fades and monitor placement.

## 0.4

- Introduced the native WPF and WebView2 companion with pinning, themes and Edge fallback.

## 0.3

- Added a per-user installer, settings, single-instance protection and recovery for the Edge window.

## 0.2

- Added Alt+Enter to toggle the existing ChatGPT window.
