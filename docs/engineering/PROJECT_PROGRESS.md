# Current project progress
Active stage: 1 — functional integration. UI redesign, research and commercial deployment stay deferred.

## Checkpoint 2026-12-17 — loopback health contract

Objective: install the operating instructions into this repository and prove the Windows host can recognize the OpenMausBot runtime on its existing loopback health route, before moving that runtime into the repo or into the Island.

Inspected:
- `D:\FYP` — Windows host is `windows/` (.NET 8 WPF, `OpenClicky.Windows` + `OpenClicky.Core`). The persistent surface is `IslandWindow` / `IslandModel`. Microphone capture stays in `BuddyDictationManager` and `RealtimeVoiceClient`. A separate `MainWindow` still exists; it is kept until the Island can host those screens.
- `D:\FYP\agent` — the OpenClicky TypeScript CLI (`@openclicky/agent`). Not the multi-agent workspace.
- `D:\Source-References\OpenMausBot` — Apache-2.0, still outside this repository. Entry `server/openmausbot.ts`, command `serve --port 8799 --data-dir <dir>`. Health is `GET /api/health` → `{ app: "openmausbot", version?, pid }` in `server/routes/status.ts`, allowed for loopback without a session (`server/request-auth.ts`). React workspace is Vite; the desktop shell is Electron. Default port 8799.
- WebView2 cannot be a child of the layered Island window. `DrawStageWindow` already documents that and hosts the page with `CoreWebView2CompositionController`. That is the embedding path to reuse, not a second top-level app window.

Decisions:
- Do not copy the OpenMausBot tree in this increment. It is a large Electron/Node workspace with its own lockfile, and auto-starting it would share or disturb an existing profile. The host looks for `OPENCLICKY_AGENT_RUNTIME` only when that directory contains `server/openmausbot.ts`. A future supervised process uses `%LOCALAPPDATA%\OpenClicky\agent-runtime`, not `~/.openmausbot`.
- Do not remove `MainWindow` or any original screen. Overlapping UI stays until the Island embedding has parity.
- The Island remains the only new surface touched by the previous motion work. This increment does not add a visible screen.

Changed:
- Instruction package installed at the repo root: `AGENTS.md`, `CLAUDE.md`, `PROJECT_MASTER_SPECIFICATION.md`, `docs/engineering/`, `.cursor/`, `.claude/`. The drop folder `instuction/` is unchanged.
- `windows/src/OpenClicky.Core/Agents/AgentRuntimeHealth.cs` — parse the health body, resolve a runtime root, build the `serve` arguments, GET the health route.
- `windows/src/OpenClicky.Windows/AppComposition.cs` — after `launch: ready`, log the configured root and the loopback probe. A down runtime does not block startup.
- `windows/tests/OpenClicky.Core.Tests/Agents/AgentRuntimeHealthTests.cs`.

Commands and results (2026-12-17, working tree on `fyp-development`):
- `dotnet test tests\OpenClicky.Core.Tests --filter FullyQualifiedName~AgentRuntimeHealthTests` — Passed, 7/7, about 2 s.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj` — succeeded, 0 errors, 1 pre-existing WFAC010 high-DPI warning, about 9 s.
- `dotnet test tests\OpenClicky.Core.Tests` — Passed, 1990/1990, about 24 s. Pre-existing warnings only: CS8604 in `CompanionManager.DrawStage.cs` and xUnit1031 in older tests.

Working: the host can tell an OpenMausBot health body from any other process on the port, and can build the serve command without launching it.

Not done, and not claimed:
- OpenMausBot source is not in this repository yet, so one launch still cannot start the team runtime.
- No screen is embedded in the Island yet. No live model call was made through the runtime.
- Original OpenClicky screens are not yet opened from the Island. `MainWindow` is still a separate window.
- Commercial gateway, accounts, metering and payments are not started.

Blockers:
- Vendoring OpenMausBot requires keeping its Apache-2.0 notice beside the existing MIT notice, excluding `node_modules` and any local credentials. The working tree's `LICENSE` file is modified and must be reviewed before any commit; do not publish with the license text removed.
- Embedding the React workspace has to go through the DrawStage composition host. A normal WPF WebView2 inside the transparent Island draws nothing.

Next increment after the health contract: open the existing workspace from the Island. Done in the following checkpoint.

## Checkpoint 2026-12-17 — team workspace on the Island

Objective: one control on the existing Island expands it into the OpenMausBot workspace, and opening that page starts the runtime on loopback. Original screens stay.

Decisions:
- The Island window is layered, so a WebView2 child cannot draw in it (`DrawStageWindow` already records this). The team page is an owned opaque window with no taskbar button, placed over the open island's slot, hidden when the island collapses. It is not a second application and it only navigates to `127.0.0.1:8799`.
- The runtime is not copied into the repo in this increment. The host reads `OPENCLICKY_AGENT_RUNTIME`, then `%LOCALAPPDATA%\OpenClicky\agent-runtime-root.txt`. On this machine that file points at `D:\Source-References\OpenMausBot`. The server's data directory is `%LOCALAPPDATA%\OpenClicky\agent-runtime`, not the standalone profile.
- The server starts when Team is opened, not at every launch. Shutdown kills only the process this app started.

Changed:
- `IslandComponentRegistry.WorkspaceId` ("Team"), sized by `IslandWorkspaceLayout` (1100×680, shrunk to the work area). Selecting it pins the island open.
- Band button and capsule entry call `SelectComponent`.
- `AgentWorkspaceWindow`, `AgentRuntimeSupervisor`.
- Quit disposes the supervisor.

Commands and results:
- `dotnet test ... IslandComponentsTests|AgentRuntimeHealthTests|LocalizationTests` — Passed, 41/41.
- `dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj` — succeeded, 0 errors, pre-existing WFAC010 warning.
- On this PC, `node --experimental-strip-types server/openmausbot.ts serve --port 8799 --data-dir %LOCALAPPDATA%\OpenClicky\agent-runtime` answered `GET /api/health` with `{"app":"openmausbot","version":"0.1.204",...}` and `doctor.problems: []`. The process was then stopped. The Island page itself was not clicked in a live session.

Working: the Island can grow to the workspace size and stay pinned; the host knows how to start and recognize the runtime.

Not verified in a live click: WebView2 focus, typing, DPI, a second monitor, and collapse while a task runs.

Blockers:
- OpenMausBot source is still outside this repository. One install cannot yet carry the runtime without that checkout or the path file.
- The server log says the open-source edition has no `license.key`. That is recorded, not bypassed.
- No model call was made. Real inference is the next milestone after the page is on screen.
- `LICENSE` in the working tree is still modified and must be reviewed before a commit.
