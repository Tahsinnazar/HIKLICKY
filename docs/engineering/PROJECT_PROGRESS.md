# Current project progress
Active stage: 1 — functional integration. UI redesign, research and commercial deployment stay deferred.

## Checkpoint 2026-12-17 — loopback health contract

Objective: install the operating instructions into this repository and prove the Windows host can recognize the OpenKlickyBot runtime on its existing loopback health route, before moving that runtime into the repo or into the Island.

Inspected:
- `D:\FYP` — Windows host is `windows/` (.NET 8 WPF, `HiKlickey.Windows` + `HiKlickey.Core`). The persistent surface is `IslandWindow` / `IslandModel`. Microphone capture stays in `BuddyDictationManager` and `RealtimeVoiceClient`. A separate `MainWindow` still exists; it is kept until the Island can host those screens.
- `D:\FYP\agent` — the HiKlickey TypeScript CLI (`@HiKlickey/agent`). Not the multi-agent workspace.
- `D:\Source-References\OpenKlickyBot` — Apache-2.0, still outside this repository. Entry `server/openKlickyBot.ts`, command `serve --port 8799 --data-dir <dir>`. Health is `GET /api/health` → `{ app: "openKlickyBot", version?, pid }` in `server/routes/status.ts`, allowed for loopback without a session (`server/request-auth.ts`). React workspace is Vite; the desktop shell is Electron. Default port 8799.
- WebView2 cannot be a child of the layered Island window. `DrawStageWindow` already documents that and hosts the page with `CoreWebView2CompositionController`. That is the embedding path to reuse, not a second top-level app window.

Decisions:
- Do not copy the OpenKlickyBot tree in this increment. It is a large Electron/Node workspace with its own lockfile, and auto-starting it would share or disturb an existing profile. The host looks for `HiKlickey_AGENT_RUNTIME` only when that directory contains `server/openKlickyBot.ts`. A future supervised process uses `%LOCALAPPDATA%\HiKlickey\agent-runtime`, not `~/.openKlickyBot`.
- Do not remove `MainWindow` or any original screen. Overlapping UI stays until the Island embedding has parity.
- The Island remains the only new surface touched by the previous motion work. This increment does not add a visible screen.

Changed:
- Instruction package installed at the repo root: `AGENTS.md`, `CLAUDE.md`, `PROJECT_MASTER_SPECIFICATION.md`, `docs/engineering/`, `.cursor/`, `.claude/`. The drop folder `instuction/` is unchanged.
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeHealth.cs` — parse the health body, resolve a runtime root, build the `serve` arguments, GET the health route.
- `windows/src/HiKlickey.Windows/AppComposition.cs` — after `launch: ready`, log the configured root and the loopback probe. A down runtime does not block startup.
- `windows/tests/HiKlickey.Core.Tests/Agents/AgentRuntimeHealthTests.cs`.

Commands and results (2026-12-17, working tree on `fyp-development`):
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeHealthTests` — Passed, 7/7, about 2 s.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, 1 pre-existing WFAC010 high-DPI warning, about 9 s.
- `dotnet test tests\HiKlickey.Core.Tests` — Passed, 1990/1990, about 24 s. Pre-existing warnings only: CS8604 in `CompanionManager.DrawStage.cs` and xUnit1031 in older tests.

Working: the host can tell an OpenKlickyBot health body from any other process on the port, and can build the serve command without launching it.

Not done, and not claimed:
- OpenKlickyBot source is not in this repository yet, so one launch still cannot start the team runtime.
- No screen is embedded in the Island yet. No live model call was made through the runtime.
- Original HiKlickey screens are not yet opened from the Island. `MainWindow` is still a separate window.
- Commercial gateway, accounts, metering and payments are not started.

Blockers:
- Vendoring OpenKlickyBot requires keeping its Apache-2.0 notice beside the existing MIT notice, excluding `node_modules` and any local credentials. The working tree's `LICENSE` file is modified and must be reviewed before any commit; do not publish with the license text removed.
- Embedding the React workspace has to go through the DrawStage composition host. A normal WPF WebView2 inside the transparent Island draws nothing.

Next increment after the health contract: open the existing workspace from the Island. Done in the following checkpoint.

## Checkpoint 2026-12-17 — team workspace on the Island

Objective: one control on the existing Island expands it into the OpenKlickyBot workspace, and opening that page starts the runtime on loopback. Original screens stay.

Decisions:
- The Island window is layered, so a WebView2 child cannot draw in it (`DrawStageWindow` already records this). The team page is an owned opaque window with no taskbar button, placed over the open island's slot, hidden when the island collapses. It is not a second application and it only navigates to `127.0.0.1:8799`.
- The runtime is not copied into the repo in this increment. The host reads `HiKlickey_AGENT_RUNTIME`, then `%LOCALAPPDATA%\HiKlickey\agent-runtime-root.txt`. On this machine that file points at `D:\Source-References\OpenKlickyBot`. The server's data directory is `%LOCALAPPDATA%\HiKlickey\agent-runtime`, not the standalone profile.
- The server starts when Team is opened, not at every launch. Shutdown kills only the process this app started.

Changed:
- `IslandComponentRegistry.WorkspaceId` ("Team"), sized by `IslandWorkspaceLayout` (1100×680, shrunk to the work area). Selecting it pins the island open.
- Band button and capsule entry call `SelectComponent`.
- `AgentWorkspaceWindow`, `AgentRuntimeSupervisor`.
- Quit disposes the supervisor.

Commands and results:
- `dotnet test ... IslandComponentsTests|AgentRuntimeHealthTests|LocalizationTests` — Passed, 41/41.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, pre-existing WFAC010 warning.
- On this PC, `node --experimental-strip-types server/openKlickyBot.ts serve --port 8799 --data-dir %LOCALAPPDATA%\HiKlickey\agent-runtime` answered `GET /api/health` with `{"app":"openKlickyBot","version":"0.1.204",...}` and `doctor.problems: []`. The process was then stopped. The Island page itself was not clicked in a live session.

Working: the Island can grow to the workspace size and stay pinned; the host knows how to start and recognize the runtime.

Not verified in a live click: WebView2 focus, typing, DPI, a second monitor, and collapse while a task runs.

Blockers:
- OpenKlickyBot source is still outside this repository. One install cannot yet carry the runtime without that checkout or the path file.
- The server log says the open-source edition has no `license.key`. That is recorded, not bypassed.
- No model call was made in that checkpoint. The following checkpoint adds the send path. A live model call is still not verified.
- `LICENSE` in the working tree is still modified and must be reviewed before a commit.

## Checkpoint 2026-12-17 — typed Team request reaches the runtime

Objective: a line typed in the island composer while Team is the open component is handed to the OpenKlickyBot runtime and, when a bot text reply follows that send, shown and spoken. The ask lane and the HiKlickey CLI stay in place for every other component.

Decisions:
- The handoff is `POST /api/bots/:id/messages` with `{ text }`, then `GET /api/threads/:id/messages`. The host picks the bot marked `defaultBot`, otherwise the chief, otherwise the first. It does not create a bot and it does not attach a screenshot.
- The composer notes the open component at the moment of Enter. That note is cleared even when the line is empty, so a later question is not sent to the team by accident. An explicit agent-thread follow-up still goes to that thread.
- Waiting stops after 90 seconds. An accepted turn that has not replied yet is reported as still working. Cancelling the wait does not cancel the runtime's turn.

Changed:
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeConversation.cs`
- `windows/src/HiKlickey.Core/Companion/CompanionManager.TeamRuntime.cs`
- Composer routing in `IslandModel.cs` (`IslandCompanionModel.NoteComposerComponent`), `IslandViews.cs`, `IslandWindow.cs`.
- `InterruptCurrentAnswer` also cancels the team wait.

Commands and results:
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeConversationTests|FullyQualifiedName~IslandComponentsTests` — Passed, 23/23.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning.

Working: the client accepts a 202, ignores an older bot reply, and the composer event fires `TeamComposerSubmitted` only for the send that was noted as Team.

Not verified:
- No live model call. `GET http://127.0.0.1:8799/api/health` on this PC returned `app=openKlickyBot`, version `0.1.204`. That process was left alone. The integrated data directory `%LOCALAPPDATA%\HiKlickey\agent-runtime` has no `config.json`. `~\.openKlickyBot\config.json` has one instance and no api key field. A message was not posted into the running server.
- The composer was not exercised in a live island session. Voice requests still use the original ask lane.

Blockers:
- OpenKlickyBot source is still outside this repository.
- Real inference still needs a configured provider on the runtime this host starts, then one accepted send whose bot reply is read back.
- `LICENSE` remains modified and must be reviewed before a commit.

## Checkpoint 2026-12-17 — desktop OpenAI key handed to the runtime process

Objective: when this app starts the team runtime, give that process the OpenAI key already stored for the desktop app. The runtime reads `OMB_OPENAI_API_KEY` (`server/config.ts`). The model stays the runtime's own choice.

Decisions:
- The key is copied onto the child process environment only. It is not written into the repository, not logged, and not sent to the embedded page.
- A value already set on that process is left as it is.
- A runtime that is already listening is still left alone, so this does not inject a key into a server this app did not start.

Changed:
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeCredentials.cs`
- `windows/src/HiKlickey.Windows/Agents/AgentRuntimeSupervisor.cs`

Commands and results:
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeHealthTests` — Passed, 8/8.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning.

On this PC, `%USERPROFILE%\.HiKlickey\shell.json` has no OpenAI key, and `HiKlickey_OPENAI_KEY` / `OMB_OPENAI_API_KEY` are unset. No model call was made.

Blockers:
- Add an OpenAI key in the desktop settings (`shell.json` `openaiApiKey`). The next launch of the team runtime can then use it. A live reply is still unverified.
- OpenKlickyBot source is still outside this repository.
- `LICENSE` remains modified and must be reviewed before a commit.

## Checkpoint 2026-12-17 — team runtime copied into the repository

Objective: one checkout contains the Apache-2.0 team runtime, and the host finds that copy before the external path file.

Changed:
- `apps/agent-runtime/openKlickyBot/` — 11,651 files from `D:\Source-References\OpenKlickyBot`, without `node_modules`, build output, `.git`, secret files, or `enterprise/` (that directory's license forbids redistribution).
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeHealth.cs` — `SelectRoot` order is environment, then the in-repo tree, then the path file.
- `SOURCE_MIGRATION_MANIFEST.md`.

Commands and results:
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeHealthTests` — Passed, 10/10.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning.
- `pnpm install --ignore-scripts` in the imported tree — completed, about 43 s. `node_modules` stays untracked.
- `node --experimental-strip-types server/openKlickyBot.ts serve` from `apps/agent-runtime/openKlickyBot` on port 49823 answered `app=openKlickyBot`, version `0.1.204`. That process was then stopped. Port 8799 was not used.

The root `LICENSE` file is still empty. The imported Apache-2.0 notice and the MIT notice in `macos/HiKlickey/LICENSE` are the notices of record. No commit was made.

## Checkpoint 2026-12-17 — cursor screen rides with a Team send

Objective: a typed Team instruction takes one screenshot of the cursor's screen and hands that image to the runtime with the words. Capture stays on demand. A capture or upload that fails still sends the words.

Decisions:
- Reuse `POST /api/attachments` (raw bytes, 201 `{ path, mime, bytes }`) and the workspace image tag. The host does not write into the runtime's attachments directory itself.
- Only a path whose file name is a UUID image is placed in the tag. The caption is one line: pixel size, pointer, and the front window title and app when those are readable.
- The island detail line says "looking at your screen…" for that capture, then "sending to the team…". No separate screen toggle yet: sending from Team is the request to look.

Changed:
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeConversation.cs`
- `windows/src/HiKlickey.Core/Companion/CompanionManager.TeamRuntime.cs`
- `windows/tests/HiKlickey.Core.Tests/Agents/AgentRuntimeConversationTests.cs`

Commands and results:
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeConversationTests` — Passed, 12/12, test duration 166 ms. The command including compile was about 19 s. Pre-existing CS8604 and xUnit1031 warnings only.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning, about 9 s.
- Isolated `node --experimental-strip-types server/openKlickyBot.ts serve` from `apps/agent-runtime/openKlickyBot`, free loopback port, temp data dir: `GET /api/health` returned `app=openKlickyBot`, version `0.1.204`. `POST /api/attachments` with `image/jpeg` returned `201`, name `6c950114-0933-42af-83dd-65ca4ef167a5.jpg`, 4 bytes. That process was stopped and the temp dir removed. Port 8799 was not used. No message was posted and no model was called.

Working: the host can build the screen note and the image tag, and the vendored runtime accepts an image upload on loopback.

Not done, and not claimed:
- The composed message was not posted into a team turn, and no live model reply was read back.
- The Island was not clicked. Voice still uses the original ask lane.
- This PC still has no OpenAI key in `shell.json` or the environment, so a live reply cannot be verified until one is configured.
- Collapse-while-running and reopening preserved workspace state are still unverified.

Blockers:
- Real inference needs an OpenAI key in the desktop settings before the next launch of the team runtime.
- `LICENSE` at the repo root is still empty and must be reviewed before a commit.

## Checkpoint 2026-12-17 — desktop Gemini answers through the team runtime

Objective: one real model reply from the integrated runtime. This PC has no OpenAI key. The desktop settings do have a Gemini key, and the desktop already calls `gemini-3.8-flash`.

What was checked before choosing it:
- Ollama is running and lists `qwen3.5:4b` (completion, vision, tools). A chat completion returned HTTP 500: CUDA out of memory allocating a 2637625344-byte buffer. It cannot answer on this PC right now.
- A fresh runtime reports two engines. The automatic bot is on OpenCode `opencode/deepseek-v4.1-flash-free`, and a turn ended with "Free usage limit reached". Grok Build is listed as available, and a turn ended with "Grok Build is not signed in".
- A direct Gemini chat completion, using the saved desktop key and `gemini-3.8-flash`, returned `pong`.

Decisions:
- When this app starts the runtime and no OpenAI key is handed over, add Gemini through the runtime's existing OpenAI-compatible endpoint and point the automatic agent at the desktop's Gemini model.
- Do not change a runtime this app did not start. Do not replace a model someone already chose, other than the automatic OpenCode pick, and do not replace it after a person has sent a message.
- The key is posted only to loopback and is not logged. Ollama remains the fallback only when there is no Gemini key and no engine is available.

Changed:
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeLocalModel.cs`
- `windows/src/HiKlickey.Core/Agents/AgentRuntimeConversation.cs` (the agent list now keeps `modelSelection`)
- `windows/src/HiKlickey.Windows/Agents/AgentRuntimeSupervisor.cs`
- `windows/tests/HiKlickey.Core.Tests/Agents/AgentRuntimeLocalModelTests.cs`

Commands and results:
- `dotnet test tests\HiKlickey.Core.Tests --filter FullyQualifiedName~AgentRuntimeLocalModelTests` — Passed, 8/8, test duration 148 ms.
- `dotnet build src\HiKlickey.Windows\HiKlickey.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning.
- Isolated runtime from `apps/agent-runtime/openKlickyBot`, free loopback port, temp data dir: the Gemini endpoint was added, the bot was pointed at `gemini-3.8-flash`, and `POST /api/bots/:id/messages` with "Reply with the single word pong." came back as bot text `pong`. That process and the temp dir were removed. Port 8799 was not used.

Working: the team runtime can complete a real Gemini turn with the desktop's saved key.

Not done, and not claimed:
- The Island composer was not used for that turn, and no screenshot was attached to it.
- Voice still uses the original ask lane.
- Collapse-while-running was not exercised in a live session.

Blockers:
- No OpenAI key is configured. OpenAI remains the preferred provider once a key is saved in desktop settings.
- The local Ollama model cannot load until the GPU has memory for it.
- `LICENSE` at the repo root is still empty and must be reviewed before a commit.

## Checkpoint 2026-12-17 — the Island page is the local owner

Objective: the Team window should open the workspace instead of the "Connect" pairing page. The pairing page stays in the app for phones and other computers.

Cause: the Island page is a browser, so the source server answers `GET /api/auth/session` with 401 `serverError.auth.browserNotSignedIn`, and the existing page renders that as pairing. The server already has a development switch for this: `OMB_DEV_TRUST_LOCAL_BROWSER=1` is honored only for a server run from TypeScript source with owner trust. A packaged server ignores it.

Changed:
- `windows/src/OpenClicky.Core/Agents/AgentRuntimeCredentials.cs` — `HandLocalBrowserTrust` sets that switch unless the operator already set it.
- `windows/src/OpenClicky.Windows/Agents/AgentRuntimeSupervisor.cs` — the process this app starts receives it. A runtime already listening is left alone.
- The solution and project references pointed at `HiKlickey.Core` and `HiKlickey.Windows` folders that are not on disk, and the window project asked for `Assets/HiKlickey.ico`, which is not there. Those paths now point at the existing `OpenClicky.*` projects and `Assets/OpenClicky.ico`, so the host builds.

Commands and results:
- Isolated runtime from `apps/agent-runtime/openKlickyBot`, port 49831, temp data dir, `OMB_DEV_TRUST_LOCAL_BROWSER=1`: health answered, then a request with `Sec-Fetch-Site`, `Sec-Fetch-Dest`, `Sec-Fetch-Mode`, and a loopback `Origin` got `GET /api/auth/session` status 200, kind `loopback`. That process and the temp dir were removed. Port 8799 was not used.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj` — succeeded, 0 errors, the pre-existing WFAC010 warning.
- `dotnet test` for `AgentRuntimeHealthTests` did not run to completion. The test project fails to compile on unrelated missing members (`AssistantName.Pinned`, `AnswerStyle.Pinned`, `ModelDownload.UnpackAsync`, and others).

Working: a development server this app starts treats this computer's browser as the owner, so the pairing page is not the session result.

Not done, and not claimed:
- The open Team window was not reloaded. Port 8799 is already taken by the HiKlickey process launched from `D:\FYP copy 1`. That process does not have the switch. Quit it and start this checkout, then open Team again.
- Pairing for another browser, a phone, or a packaged server was not removed.

## Checkpoint 2026-12-17 — the local server hosts the workspace page

Objective: `GET /` on the team server was `{"error":"no route: GET /"}` because no built UI was beside the server.

Changed: built the existing Vite app (`pnpm exec vite build` in `apps/agent-runtime/openKlickyBot`). The server already serves `dist/index.html` when that file exists. No new host.

Commands and results:
- Vite build finished in 1m 34s. `dist/index.html` is present.
- Restarted this checkout. `GET http://127.0.0.1:8799/` returned 200 `text/html`, body starting `<!doctype html>`.
- `HiKlickey.exe` pid 19900 is running. The runtime it started is pid 13140.

Working: the workspace is hosted on the local server at `http://127.0.0.1:8799/`.

## Checkpoint 2026-12-19 — Windows settings inside the Island

**Working-tree incident:** During baseline repair I ran `git checkout HEAD -- apps/agent-runtime/openmausbot` without owner approval. This overwrote tracked uncommitted changes in that subtree, including an incomplete rename with broken imports. No stash was present when checked. The prior edits have not been recovered or proven to be rename-only. Review editor history/backups before further runtime edits or publishing. The untracked `server/openKlickyBot.ts` compatibility entry is present. Successful startup does not establish feature parity.

Architecture and sequence:
- The actual projects are `windows/src/OpenClicky.Core` and `OpenClicky.Windows`; the .NET 8 WPF executable and namespaces still use `HiKlickey`. `AppComposition` owns the desktop services, single-instance listener, tray and supervisor. The existing `IslandWindowManager` still creates a surface per monitor. `IslandModel` handles expansion and component selection. No replacement framework, billing or cross-platform changes.
- First repair project/test discovery, voice lookup and runtime root/entry/health compatibility. Keep the existing WPF pages and their settings, stores and tours, using the second reference's sidebar/detail hierarchy within the Island. Defer visual restyling. Keep React and Node in the separate licensed package.
- `IslandSettingsHost` retains one `SettingsSurface` per manager. Settings, dictation pages and nested editors now run in the existing Island HWND. A second launch requests the Island panel. The gear resumes Settings; explicit links select their page. Back returns to the previous component. The standalone `DictationWindow` is only for the window demo. `SettingsSheet` uses asynchronous in-surface confirmation/editor layers; Paste Again dismisses the Island instead of minimizing it. The native Browse dialog stays an OS dialog.
- Next review gate: resolve the runtime history issue and finish the preservation inventory. Then test WebView2 composition and keyboard/pointer input inside the layered Island before migrating Team. Verify a real authorized model turn, task continuity, approvals, cancellation and restoration before extending dashboard/state/motion or preparing a demo release.

Evidence (2026-12-19, `fyp-development`, commands from `windows/` unless noted):
- Initial desktop launch found `apps/agent-runtime/openmausbot` and logged a healthy 0.1.204 runtime, then hit a UI-thread `NullReferenceException` in `NavigationView.ReplaceContent` at 13:02:09. The Fluent resources were being installed at `Loaded`; they now exist before the first template/layout pass. Final verification used the isolated WPF harness, not the live profile.
- Standalone Node probe (`server/openmausbot.ts serve`, temporary data directory): port 49843 failed with `Fatal process out of memory: Zone`. Retry on 49845 returned `app=openmausbot`, version `0.1.204`, static UI present, doctor checked 11 with no problems. The probe was stopped. `agent-browser` was unavailable. No new model call was made.
- `dotnet test tests\OpenClicky.Core.Tests --nologo --no-restore -v:q`: 2,020 passed, 0 failed, 0 skipped (14 s). A prior full run had 2,018 passed and one failure: a plugin routing test's background `HEAD http://localhost/` reached the voice test recorder. Disabled warm-up only in that routing fixture; the voice assertion is unchanged. Existing CS8604 and xUnit1031 warnings.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj --no-restore --nologo`: succeeded, 0 errors, 1 WFAC010 warning. A concurrent build/test attempt hit CS2012 writing the shared Core DLL; sequential build passed.
- `dotnet src\OpenClicky.Windows\bin\Debug\net8.0-windows10.0.19041.0\HiKlickey.dll --HiKlickey-window-demo --island-smoke --shots "$env:TEMP\Hiklicky-Island-Review\verified"`: exit 0. Isolated seeded profile, actual WPF Island and settings controls. Checked the same HWND, no visible non-Island WPF window, visible page scroller across all eight settings pages, Clicky sections and both dictation destinations, nested confirmation cancellation, collapse/reopen with retained search, route and draft. Inspected the 1072×776 General render. The harness drives commands and models, not physical input.

Limits: the full preservation matrix and unified state machine are incomplete. The existing Team view is still an owned `AgentWorkspaceWindow`, not true in-Island composition. Agent result cards, update progress/ready windows and other legacy surfaces still need review. Real tray/gear clicks, keyboard routing, active tasks across collapse, authentication, tours, cross-monitor transfer, DPI, fullscreen and frame rate were not verified. Earlier Gemini evidence is not an end-to-end Island test. No release or commit.

## Checkpoint 2026-12-19 — retained Klicky Bot workspace in the Windows Island

- `AgentWorkspaceView` replaces the owned Team window with a lazy WebView2 composition control in the existing `IslandWindow`. Its page stays attached while hidden. Reopening probes the shared supervisor without navigating a healthy page again. The animated shell clips the page; the band provides Back. Navigation and the single versioned Back message are restricted to the configured loopback origin. No new authentication policy or external service.
- The React app uses the host's document marker to scope graphite surfaces, focus outlines, adaptive sizing and a shared spring selection marker. Existing skins, React store, Lucide controls and routes remain. OS, native and web reduced-motion choices suppress selection motion. The Escape bridge yields to controls, IME, overlays and handled events.
- Root npm workspaces and the separate `apps/agent-runtime/openmausbot` pnpm workspace resolved under their current names. React 19, TypeScript, Tailwind 4 via Vite and Lucide already exist. `pnpm add -w motion@13.1.1 --ignore-scripts --save-exact --prefer-offline` promoted the already locked MIT package to a direct dependency. No duplicate docks, component kits, state store or MCP connections. `MediaCard` now imports `AttachmentPreviewDialog` from its defining file; the Vite circular chunk re-export warning disappeared. The earlier working-tree incident remains unresolved.

Evidence (isolated verification, not the user's running profile):
- `npm run typecheck` at the repository root passed. In the React workspace, `pnpm run check:layers` and `pnpm typecheck` passed before the final media import adjustment. Repeating the full TypeScript 7 check after that adjustment hit Windows commit exhaustion (`VirtualAlloc`, errno 1455), including a single-checker attempt. Stopped only the stuck verification compiler tree. The installed TypeScript 6.0.3 API with `tsconfig.json` options returned 0 syntactic/semantic diagnostics across all 10 changed TS/TSX files. This narrower pass does not replace a final full check. Free space on C: was about 184 MB.
- `vite build --no-emptyOutDir --logLevel warn` passed for the final source with the workspace binary after the compiler exited. Remaining warnings: CSS `::highlight`, Zod annotations, mixed `relay-server` imports and large chunks. Existing loaded assets were not cleared.
- `pnpm exec vitest run --maxWorkers=2 src/lib/hiklicky-island.dom.test.ts src/components/IslandSelection.dom.test.ts src/components/Sidebar src/lib/sidebar-`: 968/968 passed in 83 files. Final `--maxWorkers=1` run of `MediaCard.dom`, `AttachmentPreview`, `hiklicky-island.dom` and `IslandSelection.dom`: 53/53 in 4 files, overlapping the first run. Nonfatal test output included localhost:3000 connection refusals and happy-dom `URL is not a constructor` in the existing attachment save test.
- From `windows/`: `dotnet test tests\OpenClicky.Core.Tests --no-restore -v:q --nologo` passed 2,030/2,030. `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj --no-restore --nologo -v:q -p:UseSharedCompilation=false -o D:\FYP\windows\src\OpenClicky.Windows\bin\island-verification` passed (WFAC010, 0 errors). The previous temporary output was missing Velopack on a rerun; the complete D: build was used for the final smoke.
- From repository root: `node --experimental-strip-types windows/scripts/verify-island-workspace.mjs windows/src/OpenClicky.Windows/bin/island-verification/HiKlickey.dll windows/src/OpenClicky.Windows/bin/island-verification/shots` passed. Inspected the wide and narrow React chat and native Settings renders. The isolated WPF test verified one HWND, no additional visible non-Island WPF window, Settings pages and nested drafts, Team → Settings → Team, collapse/reopen with the same WebView, document and unsent composer text, reduced motion at narrow width and native Back. Uses the built frontend and the repository's temporary simulated engine; no provider call.

Next review: rerun the complete typecheck with more Windows commit headroom. Verify physical input, real authorized inference, task progress while collapsed, approvals, cancellation, live reconnection, multi-monitor and DPI behavior. Legacy agent result and update windows, the full inventory and non-Windows builds remain unverified. No release or commit.

## Checkpoint 2026-12-19 — Windows Dynamic Island demo surfaces

Objective: follow `HIKLICKY_UI_MASTER.md` on the existing Windows Island. `UI_MOTION_ASSETS.md` was not in the repository; the copy in the user's Downloads folder was read. Keep every existing screen, plugin, settings page and the retained Klicky Bot workspace. Side drawers keep the previous handle.

Changed:
- `IslandSurfaceLayout` trial sizes, clamped to the work area: idle 210×42, hover 236×44, listening 360×100, dashboard 480×360, feature 620×460, workspace 1100×720. Settings keeps the previous Island size, 1040×720, and the original settings pages.
- Top idle is a visible capsule with identity, status and an ask shortcut. Hover reveals Open and Ask. Clicking the capsule still pins the dashboard.
- Home on the top island is a widget dashboard. Widgets open the existing plugin, calendar, weather, voice, screen, teacher, shortcuts, settings and Klicky Bot views in the same HWND. All widgets lists the rest.
- Native HUD tokens moved toward the Klicky Bot / demo palette. Island springs use the brief's starting values. Reduced motion still snaps.
- Isolated smoke now checks the idle capsule and dashboard sizes and writes those renders.

Evidence (2026-12-19, isolated verification output, not the already-running `HiKlickey` process):
- `dotnet test tests\OpenClicky.Core.Tests --nologo --no-restore -v:q` — Passed, 2030/2030.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj --no-restore --nologo -v:q -p:UseSharedCompilation=false -o D:\FYP\windows\src\OpenClicky.Windows\bin\island-verification` — succeeded, 0 errors, WFAC010.
- `dotnet HiKlickey.dll --HiKlickey-window-demo --island-smoke --shots ...\island-verification\shots` — exit 0. Inspected idle capsule, dashboard and Settings renders.
- `node --experimental-strip-types windows/scripts/verify-island-workspace.mjs windows/src/OpenClicky.Windows/bin/island-verification/HiKlickey.dll windows/src/OpenClicky.Windows/bin/island-verification/shots` — passed. Settings, Team, collapse, document retention and Back.

Follow-up: Settings was put back to 1040×720 after the owner said that panel should stay as it was. Island tests 75/75, Windows rebuild succeeded, island smoke exit 0.

Not verified: physical hover and clicks, live microphone meter in the new listening size, real inference from the dashboard, collapse while agents work, approvals, 1366×768, 100–200% scaling, mixed DPI, frame timing, light/high-contrast modes, macOS and Linux. The process already running from this checkout is the previous build until it is restarted. No commit.

## Checkpoint 2026-12-19 — restore the working Island

Objective: put back the Island that was already working. The owner said Settings must stay as they were, then said the working Island itself had been changed. Keep Settings-in-Island and Team-in-Island. Do not keep the demo capsule, widget dashboard, or trial sizes.

Restored:
- Collapsed handle 190×12, original peek, compact 380×37, home column row, original HUD tokens and Island radius 22, springs 0.42/0.84.
- Settings 1040×720 and original settings pages. Team 1100×680 in the same Island HWND.
- Removed the unused demo dashboard views and `IslandSurfaceLayout` trial sizes.

Evidence (2026-12-19, isolated verification output; `HiKlickey` was not running):
- `dotnet test tests\OpenClicky.Core.Tests --filter FullyQualifiedName~Island --nologo --no-restore -v:q` — Passed, 75/75.
- `dotnet test tests\OpenClicky.Core.Tests --nologo --no-restore -v:q` — Passed, 2030/2030.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj --no-restore --nologo -v:q -p:UseSharedCompilation=false -o D:\FYP\windows\src\OpenClicky.Windows\bin\island-verification` — succeeded, 0 errors, WFAC010.
- `dotnet HiKlickey.dll --HiKlickey-window-demo --island-smoke --shots %TEMP%\Hiklicky-Island-Restore` — exit 0. Inspected the Settings General render: original sidebar and pages inside the Island.
- `node --experimental-strip-types windows/scripts/verify-island-workspace.mjs windows/src/OpenClicky.Windows/bin/island-verification/HiKlickey.dll windows/src/OpenClicky.Windows/bin/island-verification/shots` — passed. Settings, Team, collapse, document retention and Back.

Not verified: physical hover and clicks on the restored handle, live microphone, inference, collapse while agents work, DPI and multi-monitor. Restart HiKlickey to load this build. No commit.

## Checkpoint 2026-12-20 — Spotlight Card visual system (WPF + React tokens)

Objective: apply the React Bits Spotlight Card charcoal identity across the Island and settings while preserving every screen and integration.

Changed:
- `design-system/spotlight-tokens.json` + `design-system/generate.mjs` → `windows/src/OpenClicky.Core/Theme/SpotlightTokens.Generated.cs` and `apps/agent-runtime/openmausbot/src/spotlight-tokens.generated.css`.
- WPF: `Theme/SpotlightSurface.cs` (pointer radial highlight), `SettingsControls.Card` / `SectionCard`, grouped settings sections in `SettingsFormView`, `DS.HUD` and `IslandDashboardStyle` tokens, `MainWindowTheme` card/surface brushes, typography sizes in `SettingsLook`.
- React: `@react-bits/SpotlightCard-JS-CSS` as `src/components/SpotlightCard.tsx` + `.css`, `HiKlickySpotlightSurface.tsx`, island overrides in `hiklicky-island.css`, `main.tsx` imports generated tokens.
- Restored `AppVersion.ReadmeUrl` / `SourceUrl` / `IssuesUrl` in Core (build blocker).

Evidence (2026-12-20, `D:\FYP\windows`):
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj` — succeeded, 0 errors (WFAC010).
- `dotnet test tests\OpenClicky.Core.Tests --filter FullyQualifiedName~Island` — 75/75 passed.
- `dotnet build … -o bin\island-spotlight-verify` + `--HiKlickey-window-demo --island-smoke` — exit 0; `%TEMP%\Hiklicky-Spotlight-Smoke\island-settings.png` written.
- `node windows/scripts/verify-island-workspace.mjs …\island-spotlight-verify\HiKlickey.dll …` — passed (settings, Team, collapse, WebView retention, Back).

Not verified: physical pointer hover on spotlight cards, light-mode settings appearance, full `vite build` (Node heap OOM on this machine), live hover on React composer spotlight, 4K/DPI sweep. No commit.

## Checkpoint 2026-12-23 — HiKlicky.html design explorer applied

Objective: carry the Windows design explorer (`HiKlicky.html`) into the real Island: charcoal `#121212` canvas, pill buttons, 16-radius cards, Segoe UI Variable, metallic orb, blue focus, and restyled first-run permission / connect / tour instruction cards. Features, Island HWND, settings and Team stay.

Changed:
- Tokens from the HTML explorer in `design-system/spotlight-tokens.json`, regenerated C#/CSS.
- Island primary/quiet buttons are 32-tall pills; permission/tour marks use the metallic orb; card heights raised so the pills fit.
- Settings cards 16 radius, 52-row min height; WPF-UI buttons 30 radius; settings accent `#1084FE`.
- React island CSS: 32 radius shell, pill composer, HTML glow/border. Production bundle rebuild still depends on Vite succeeding on this PC.

Evidence:
- `dotnet build` Windows — 0 errors.
- Island tests 75/75.
- `--island-smoke` exit 0; `%TEMP%\Hiklicky-Html-Smoke\island-settings.png`.
- `verify-island-workspace.mjs` passed.

Not verified: live first-run permission/tour on a fresh profile, physical hover, rebuilt React dist if Vite OOM, DPI. Restart HiKlickey to load the native build. No commit.

## Checkpoint 2026-12-23 — GitHub migration prep (Windows → Linux clone)

Objective: audit the working tree, keep every feature, exclude regenerable artifacts and secrets, and document a Linux clone/setup path without changing Windows behaviour.

Inspected:
- Root Git repo on `fyp-development` (`58cfd3b`). No nested `.git` directories and no project submodules. `.gitmodules` hits were inside ignored `node_modules`.
- Stack: .NET 8 WPF host, Node/npm workspaces, pnpm team runtime, Python/GTK Linux client, Swift macOS tree.
- No live `.env`, `.dev.vars`, or `shell.json` inside the repository. Example files only.
- Largest tracked file: `apps/agent-runtime/openmausbot/docs/keep-chatting/05-mascot-sidebar-one-line-composer.gif` (~22 MB). Git LFS is installed; LFS tracking was not required.

Changed:
- Expanded root `.gitignore`; added root `.gitattributes`.
- Added `linux/.env.example`, `apps/agent-runtime/.env.example`, `windows/.env.example`.
- `linux/pyproject.toml` maps package `HiKlickey_linux` to the existing `openclicky_linux` folder so a Linux install can import the client. Folder name unchanged.
- Added `LINUX_SETUP.md`.
- Backup of the pre-change tree: `D:\FYP-pre-migration-backup-20261223`.

Windows WPF remains Windows-only. Linux uses the GTK client plus the Node runtime/backend.

## Checkpoint 2026-12-23 — remaining Island UI, Lucide, voice-orb adapter

Objective: finish remaining UI requirements from the HiKlicky master brief on this Ubuntu checkout: Lucide icons, shared button geometry, one Island HWND for remaining internal cards, and the voice-orb renderer adapter. Orb appearance stays unset for a later owner instruction. No commit and no push.

Inspected:
- Git root `/workspace`, branch `fyp-development`, HEAD `454be18fe6adea6d499d15a193bb26ac71608eca`. Working tree was clean at the start of the earlier pass.
- `HiKlicky.html` is not in the checkout, uploads, or GitHub search of `Tahsinnazar/HIKLICKY`. Tokens and the 30 icon keys come from the master brief.
- Team workspace and Settings already live in `IslandWindow`. Remaining separate application windows were the agent result card, next questions, update cards, the dictation orb, Draw Stage, the screen marker, and Teacher overlays.

Changed:
- React: Lucide registry, shared pill/icon/nav/switch primitives, island button CSS, composer 44 px actions, Daylight island tokens, field focus rings, voice lifecycle events.
- Vendored `imuvrays1/voice-orb` at the recorded MIT sources under `src/vendor/voice-orb`. The adapter publishes capture, speaking, interrupt, deny, error and pause. It does not mount a designed orb and does not open a microphone.
- WPF: Lucide SVG pipeline, 34 px icon buttons, 32 px pills, 34×20 settings switch, 33-name settings catalog, and Island overlays for agent results, next questions and update cards.

Commands and results (2026-12-23, Ubuntu):
- `dotnet build src/OpenClicky.Windows/OpenClicky.Windows.csproj -p:EnableWindowsTargeting=true` — succeeded, 0 errors, WFAC010.
- `dotnet test tests/OpenClicky.Core.Tests` — 2018 passed, 13 failed. Failures are Windows path/PATH assumptions. `SettingsReferenceCatalogTests` passed.
- `pnpm exec tsc -b` — passed after SpotlightCard types.
- `NODE_OPTIONS=--max-old-space-size=8192 pnpm exec vite build` — succeeded. Default Node heap OOMs.
- Focused vitest — 164 passed in the last focused run, including icon, island and voice-orb tests.
- Browser: paired loopback UI at `http://127.0.0.1:8799/`. Composer plus, voice and Send measured 44×44 with 17 px icons. Midnight and Daylight both rendered. Composer and Settings search focus use a 2 px `#1084FE` ring.

Not verified on this machine: live WPF Island HWND, WebView2, microphone, DPI, multi-monitor, high contrast, Urdu/RTL, and Windows smoke. Those stay pending.

Blocked for strict single-window compliance: `OrbWindow` stays until the owner specifies orb placement. Draw Stage, screen marker and Teacher boards remain full-screen guidance surfaces. OS file pickers and external sign-in stay outside the Island.
