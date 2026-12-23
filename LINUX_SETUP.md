# HiKlicky on Linux — clone, restore, configure, start

This repository is the Windows FYP working tree (`D:\FYP` on the original machine). It contains:

| Path | What it is | Runs on Linux? |
|---|---|---|
| `windows/` | .NET 8 WPF Dynamic Island host (`HiKlickey`) | **No.** WPF, WebView2, WinForms tray, and Windows UI Automation are Windows-only. |
| `linux/` | GTK 3 / Python desktop client | **Yes.** This is the native Linux app. |
| `apps/agent-runtime/openmausbot/` | Node 24 team runtime and React workspace | **Yes**, as a loopback Node server. Electron desktop packaging is optional. |
| `backend/` | Hono key-holding backend | **Yes.** |
| `agent/` | TypeScript CLI | **Yes.** |
| `macos/` | Swift macOS app | **No.** |

Windows support is unchanged. Do not delete `windows/` when working on Linux.

A full pre-migration backup of the Windows tree is at `D:\FYP-pre-migration-backup-20261223` on the original PC.

## 1. Clone from GitHub

The private repository is `https://github.com/Tahsinnazar/HIKLICKY.git`.

```bash
sudo apt update
sudo apt install -y git git-lfs
git lfs install

git clone https://github.com/Tahsinnazar/HIKLICKY.git
cd HIKLICKY
git checkout fyp-development   # or main, if that is the branch you pushed
```

If the clone asks for credentials, use a GitHub personal access token with `repo` scope, or `gh auth login`.

Confirm the tree:

```bash
test -f AGENTS.md && test -d windows && test -d linux && test -d apps/agent-runtime/openmausbot && test -f package-lock.json && echo "required roots present"
```

Git LFS is installed for future large assets. The current tree does not require LFS objects: the largest tracked file is about 22 MB.

## 2. System packages

Debian / Ubuntu:

```bash
sudo apt install -y \
  python3 python3-venv python3-gi gir1.2-gtk-3.0 \
  pulseaudio-utils gstreamer1.0-pipewire gir1.2-gstreamer-1.0 \
  xvfb tesseract-ocr ffmpeg \
  build-essential curl ca-certificates
```

Install Node.js 24 (the team runtime requires `>=24`; the root workspace requires `>=22`):

```bash
curl -fsSL https://deb.nodesource.com/setup_24.x | sudo -E bash -
sudo apt install -y nodejs
node -v
npm -v
corepack enable
corepack prepare pnpm@10.33.0 --activate
pnpm -v
```

Optional, only if you will compile the Rust relay/connector:

```bash
sudo apt install -y cargo rustc
```

The Windows host needs the .NET 8 SDK and is **not** started on Linux:

```bash
# Windows only:
# winget install Microsoft.DotNet.SDK.8
```

## 3. Restore dependencies

From the repository root:

```bash
# Root npm workspaces: backend + agent CLI
npm ci

# Team runtime (separate pnpm workspace; do not hoist into the root)
cd apps/agent-runtime/openmausbot
pnpm install --frozen-lockfile
cd ../../..

# Linux GTK client
cd linux
python3 -m venv --system-site-packages .venv
.venv/bin/pip install -U pip
.venv/bin/pip install -e '.[test,offline]'
cd ..
```

`linux/pyproject.toml` maps the import package `HiKlickey_linux` onto the on-disk folder `linux/openclicky_linux`. Do not rename that folder.

Lockfiles that must stay in the clone:

- `package-lock.json`
- `apps/agent-runtime/openmausbot/pnpm-lock.yaml`
- `apps/agent-runtime/openmausbot/relay/pnpm-lock.yaml`
- `apps/agent-runtime/openmausbot/relay/rust/Cargo.lock`
- `apps/agent-runtime/openmausbot/connector/rust/Cargo.lock`

## 4. Configuration and secrets

Never commit real keys. Copy the examples and fill them locally:

```bash
cp .env.example .env
cp backend/.dev.vars.example backend/.dev.vars
cp apps/agent-runtime/.env.example apps/agent-runtime/.env
cp linux/.env.example linux/.env
# Optional runtime deploy files:
# cp apps/agent-runtime/openmausbot/.env.example apps/agent-runtime/openmausbot/.env
```

Edit those files and set only the keys you own. The Linux client also reads `~/.HiKlickey/shell.json` (same file family as the Mac/Windows apps). Environment variables `HiKlickey_OPENAI_KEY`, `HiKlickey_ANTHROPIC_KEY`, and `HiKlickey_OPENROUTER_KEY` override that file.

The team runtime reads `OMB_OPENAI_API_KEY` and `OMB_GEMINI_API_KEY`. Keep provider keys off GitHub.

Generate a backend session secret if you run the backend locally:

```bash
openssl rand -hex 32
```

Put that value in `SESSION_TOKEN_SECRET` in `.env` / `backend/.dev.vars`.

## 5. Start the Linux pieces

### 5.1 Linux desktop client

```bash
cd linux
.venv/bin/HiKlickey-linux --check
.venv/bin/HiKlickey-linux
```

Or the user installer (creates `~/.local/HiKlickey`):

```bash
sh linux/install.sh
```

On Wayland the first run asks for keyboard/pointer permission and screen sharing. Guide: `docs/linux.md` and `linux/README.md`.

### 5.2 Team runtime (loopback)

Build the React workspace once, then serve:

```bash
cd apps/agent-runtime/openmausbot
pnpm exec vite build
# Use a free port and a throwaway data directory for first verification.
node --experimental-strip-types server/openKlickyBot.ts serve --port 8799 --data-dir "$HOME/.local/share/HiKlickey/agent-runtime"
```

Health check from another terminal:

```bash
curl -sS http://127.0.0.1:8799/api/health
```

Expect JSON with `"app"` equal to `openKlickyBot` or `openmausbot`.

The Windows Island embeds this page through WebView2. On Linux, open `http://127.0.0.1:8799/` in a browser. There is no WPF Island host on Linux.

For a source server that should treat the local browser as the owner:

```bash
OMB_DEV_TRUST_LOCAL_BROWSER=1 node --experimental-strip-types server/openKlickyBot.ts serve --port 8799 --data-dir "$HOME/.local/share/HiKlickey/agent-runtime"
```

### 5.3 Backend and agent CLI

```bash
# terminal A
npm run dev:backend

# terminal B, after the backend is up
npm run dev --workspace agent
```

Default local backend URL is typically `http://localhost:8787`. Point the CLI at it with `BACKEND_URL` if needed.

## 6. Tests you can run on Linux

```bash
# Linux client unit tests (X11 scenarios need xvfb)
cd linux && .venv/bin/python -m pytest && cd ..

# Root workspaces
npm test
npm run typecheck

# Team runtime (long; needs the pnpm install above)
cd apps/agent-runtime/openmausbot
pnpm run check:layers
pnpm typecheck
pnpm exec vitest run --maxWorkers=2
```

Windows-only tests (`dotnet test` under `windows/`) stay on Windows.

## 7. What will not work on Linux

These are platform limits, not missing files:

- `windows/src/OpenClicky.Windows` — WPF, WebView2, WinForms `NotifyIcon`, Windows 10 TFM `net8.0-windows10.0.19041.0`.
- Windows UI Automation, WinRT speech, and `windows/scripts/*.ps1` helpers.
- `macos/` SwiftUI / AppKit / ScreenCaptureKit.
- The professor-demo path “one Windows launch → Dynamic Island → team runtime” remains a Windows flow.

Use the Linux GTK client for desktop assistance on Linux, and the Node runtime/backend/CLI for the shared services.

## 8. Windows clone of the same repository

On Windows, keep using the existing host. After clone:

```powershell
git clone https://github.com/Tahsinnazar/HIKLICKY.git
cd HIKLICKY
npm ci
cd apps\agent-runtime\openmausbot
pnpm install --frozen-lockfile
pnpm exec vite build
cd ..\..\..\windows
dotnet restore OpenClicky.Windows.sln
dotnet build src\OpenClicky.Windows\OpenClicky.Windows.csproj
dotnet test tests\OpenClicky.Core.Tests
```

Copy `.env.example` files the same way as on Linux. Do not copy `node_modules`, `bin/`, or `obj/` between machines; restore them from the lockfiles.

## 9. Known repository notes

- Root `LICENSE` is currently empty. The MIT notice is in `macos/OpenClicky/LICENSE`. The team runtime is Apache-2.0 (`apps/agent-runtime/openmausbot/LICENSE`). Review before publishing.
- Nested `.git` directories were not present except the repository root. `node_modules` packages that ship `.gitmodules` are ignored.
- `enterprise/` from the upstream team runtime was not vendored (license forbids redistribution).
