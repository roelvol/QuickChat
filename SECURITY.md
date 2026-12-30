# Security policy

Security fixes target the latest stable release.

## Reporting a concern

Use [GitHub private vulnerability reporting](https://github.com/roelvol/QuickChat/security/advisories/new) when available. If unavailable, open an issue asking the maintainer to arrange a private channel. Keep technical details private until a fix is available.

Include the app version, Windows version, affected feature, expected behavior and a minimal example using invented data. Never attach credentials, actual clipboard contents, prompts, cookies or the WebView2 profile.

## Trust boundaries

- Quick Chat runs as the current Windows user. It assumes that user's desktop and account are trusted. A shortcut message is not proof of identity.
- ChatGPT receives content placed in its page. An attachment can upload as soon as it is pasted. The app does not press Send. Keep sensitive data out of shortcuts, prompt templates and backups.
- Quick Chat includes no first-party analytics. ChatGPT, identity providers, Microsoft runtimes and GitHub operate under their own policies. Optional update checks send the app version to GitHub.
- The project publishes unsigned binaries. Verify downloads against the SHA-256 digest on the [official release](https://github.com/roelvol/QuickChat/releases). The checksum and executable share the same trust source. They cannot establish an independent publisher identity.
- Startup rollback protects the executable during an in-app update. Keep separate backups of your settings. An interrupted update or locked file may require manual recovery as described in the [README](README.md).
