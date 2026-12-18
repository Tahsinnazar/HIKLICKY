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
