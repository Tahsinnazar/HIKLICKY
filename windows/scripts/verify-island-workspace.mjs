// Run with Node 24 after the pnpm frontend build and the Windows desktop build.
// Only the repository's temporary verification server is used, never port 8799.
import { spawn } from "node:child_process";
import { access } from "node:fs/promises";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { launchVerificationServer } from "../../apps/agent-runtime/openmausbot/scripts/control-omb.ts";

const host = process.argv[2] ? resolve(process.argv[2]) : fileURLToPath(new URL(
  "../src/OpenClicky.Windows/bin/Debug/net8.0-windows10.0.19041.0/HiKlickey.dll", import.meta.url,
));
const dist = fileURLToPath(new URL("../../apps/agent-runtime/openmausbot/dist/", import.meta.url));
await Promise.all([access(host), access(resolve(dist, "index.html"))]);
const fixture = await launchVerificationServer(process.env, undefined, undefined, undefined, undefined, undefined, [], undefined, dist);
try {
  const args = [host, "--HiKlickey-window-demo", "--island-smoke", "--workspace-fixture", fixture.info.url];
  if (process.argv[3]) args.push("--shots", resolve(process.argv[3]));
  const result = await new Promise((done, reject) => {
    const child = spawn("dotnet", args, { stdio: "inherit", timeout: 90_000 });
    child.once("error", reject);
    child.once("exit", done);
  });
  if (result !== 0) throw new Error(`Island smoke failed (exit ${result}).`);
  console.log("Island settings, Team, collapse, document retention and Back passed.");
} finally {
  await fixture.close();
}
