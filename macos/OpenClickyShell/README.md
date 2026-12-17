# HiKlickey Shell (minimal SwiftPM panel)

A menu-bar app (no Dock icon) with a floating panel that drives the `HiKlickey` CLI. **The primary
native shell is now `macos/HiKlickey`** (the vendored open-source Clicky app with cursor buddy,
push-to-talk, and pointing). This package stays as a dependency-free harness: it builds with
`swift build`, needs no signing, and its `--smoke-run` mode exercises the CLI → Codex → backend
chain headlessly.

```
cd macos/HiKlickeyShell
swift build -c release            # or: swift run
.build/release/HiKlickeyShell     # menu-bar icon appears; ⌥Space toggles the panel
.build/release/HiKlickeyShell --smoke   # start, print wiring, exit (headless check)
```

Settings live in `~/.HiKlickey/shell.json` (created via the menu → Open Settings File):

```json
{
  "cliCommand": ["node", "/path/to/HiKlickey/agent/dist/cli.js"],
  "backendUrl": "http://localhost:8787",
  "token": "<supabase jwt or session token>",
  "workspace": "/Users/you/HiKlickey",
  "model": "",
  "voiceSeconds": 5
}
```

What the panel does:

- Text → `HiKlickey do "<text>"` (gate decides ask vs. agent); "Follow thread" resumes the last thread.
- 📷 → adds `--screenshot` to the next request (`screencapture`, needs Screen Recording permission for this app).
- 🎤 → `HiKlickey voice --seconds N` (ffmpeg microphone capture, needs Microphone permission).
- 〰 → `HiKlickey talk` (always-on OpenAI Realtime conversation; Stop sends SIGINT to hang up).
- Output streams into the panel; thread ids are picked up from the CLI's stderr.

Next steps for the shell: OpenAI Realtime voice (`POST /agent/realtime/session` already mints the
ephemeral secret), agent cards/timeline from `--json` output, active-document reading, permissions
onboarding, Sparkle updates, and a proper app bundle with `LSUIElement` + entitlements.
