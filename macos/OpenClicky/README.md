# HiKlickey for macOS

The native HiKlickey app: a menu-bar companion that lives next to your cursor, sees your screen,
listens when you hold ctrl+option, talks back, points at things, and hands real work to the
HiKlickey agent.

This app started as a fork of the original open-source Clicky companion app (MIT; the copyright
holder is named in `LICENSE`). Everything provider-facing now goes through the HiKlickey backend,
and an **Agent mode** routes "do work" requests to a Codex thread. `HiKlickey.md` has the full
rename map and the list of integration changes.

## Build and run

```bash
open HiKlickey.xcodeproj    # set your signing team under Signing & Capabilities, then Run
```

Requirements: macOS 14.2+, Xcode 15+, the HiKlickey backend running, and `~/.HiKlickey/shell.json`
with your backend URL, token, and CLI command (see the repository README, "Run the macOS app").

Permissions the app asks for on first run: Microphone, Screen Recording, Accessibility (for the
global push-to-talk shortcut), and Speech Recognition (only for the Apple transcription provider).

## Headless checks

```bash
xcodebuild -project HiKlickey.xcodeproj -scheme HiKlickey build CODE_SIGNING_ALLOWED=NO
HiKlickey.app/Contents/MacOS/HiKlickey --HiKlickey-smoke-run "create a file called x.txt containing 'y'"
```
