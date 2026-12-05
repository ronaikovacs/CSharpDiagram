// T-0006 spike: acquire a .NET 10 runtime via the .NET Install Tool, start the engine, JSON-RPC round trips.
const vscode = require("vscode");
const cp = require("child_process");
const fs = require("fs");
const path = require("path");
const rpc = require("vscode-jsonrpc/node");

const EXT_ID = "csd-spike.t0006-engine-spike";
let logFile, out;
const t0 = Date.now();
function log(event, data = {}) {
  const line = JSON.stringify({ ms: Date.now() - t0, event, ...data });
  fs.appendFileSync(logFile, line + "\n");
  out.appendLine(line);
}
const timed = async (name, f) => {
  const s = performance.now();
  try { const r = await f(); log(name, { ok: true, ms: +(performance.now() - s).toFixed(1), result: r }); return r; }
  catch (e) { log(name, { ok: false, ms: +(performance.now() - s).toFixed(1), error: String(e?.message ?? e), code: e?.code }); return undefined; }
};

async function activate(context) {
  out = vscode.window.createOutputChannel("T6 engine");
  logFile = path.join(vscode.workspace.workspaceFolders?.[0]?.uri.fsPath ?? context.extensionPath, "engine-log.jsonl");
  log("activate", { vscode: vscode.version, platform: process.platform, arch: process.arch });

  // 1. Runtime: an existing .NET 10+ runtime first, otherwise acquire (download into the extension's storage).
  const found = await timed("dotnet.findPath", () => vscode.commands.executeCommand("dotnet.findPath", {
    acquireContext: { version: "10.0", requestingExtensionId: EXT_ID, mode: "runtime", architecture: process.arch },
    versionSpecRequirement: "greater_than_or_equal",
    rejectPreviews: true,
  }));
  const acquired = await timed("dotnet.acquire", () => vscode.commands.executeCommand("dotnet.acquire", { version: "10.0", requestingExtensionId: EXT_ID, mode: "runtime" }));
  await timed("dotnet.acquire (cached, 2nd call)", () => vscode.commands.executeCommand("dotnet.acquire", { version: "10.0", requestingExtensionId: EXT_ID, mode: "runtime" }));
  await timed("dotnet.acquire (bad version, error path)", () => vscode.commands.executeCommand("dotnet.acquire", { version: "99.0", requestingExtensionId: EXT_ID, mode: "runtime" }));
  const dotnet = acquired?.dotnetPath ?? found?.dotnetPath;
  if (!dotnet) { log("no runtime"); return; }

  // 2. Start the engine and round-trip.
  const dll = path.join(context.extensionPath, "engine", "Csd.Engine.dll");
  const sample = fs.readFileSync(path.join(context.extensionPath, "..", "..", "..", "examples", "AbstractFactory", "AbstractFactory.csd"), "utf8");

  async function startEngine(label) {
    const s = performance.now();
    const proc = cp.spawn(dotnet, [dll], { stdio: ["pipe", "pipe", "pipe"] });
    proc.stderr.on("data", (d) => log("engine stderr", { label, text: d.toString().trim() }));
    const conn = rpc.createMessageConnection(new rpc.StreamMessageReader(proc.stdout), new rpc.StreamMessageWriter(proc.stdin));
    // On exit, dispose the connection: vscode-jsonrpc does not reject pending requests when the stream just ends.
    const exited = new Promise((res) => proc.on("exit", (code, signal) => { log("engine exit", { label, code, signal }); conn.dispose(); res(code); }));
    conn.onClose(() => log("connection closed", { label }));
    conn.onError((e) => log("connection error", { label, error: String(e?.[0]?.message ?? e) }));
    conn.listen();
    const init = await conn.sendRequest("initialize", { protocolVersion: "0.1", client: "vscode" });
    log("initialize", { label, msFromSpawn: +(performance.now() - s).toFixed(1), init });
    return { proc, conn, exited };
  }

  let e = await startEngine("first");
  await timed("diagram/parse #1 (cold Roslyn)", () => e.conn.sendRequest("diagram/parse", { text: sample }));
  await timed("diagram/parse #2 (warm)", () => e.conn.sendRequest("diagram/parse", { text: sample }));
  const rt = [];
  for (let i = 0; i < 20; i++) { const s = performance.now(); await e.conn.sendRequest("initialize", { protocolVersion: "0.1", client: "vscode" }); rt.push(performance.now() - s); }
  log("round trip x20", { avgMs: +(rt.reduce((a, b) => a + b) / rt.length).toFixed(2), maxMs: +Math.max(...rt).toFixed(2) });

  // 3. Cancellation: $/cancelRequest via a CancellationToken.
  const cts = new rpc.CancellationTokenSource();
  const slow = timed("debug/slow cancelled after 200 ms", () => e.conn.sendRequest("debug/slow", cts.token));
  setTimeout(() => cts.cancel(), 200);
  await slow;
  await timed("unknown method", () => e.conn.sendRequest("diagram/nope", {}));

  // 4. Crash and restart.
  const pending = timed("request pending during crash", () => e.conn.sendRequest("debug/slow"));
  e.conn.sendNotification("debug/crash");
  await e.exited; await pending;
  e = await startEngine("restart");
  await timed("diagram/parse after restart", () => e.conn.sendRequest("diagram/parse", { text: sample }));

  // 5. Orderly shutdown.
  await timed("shutdown", () => e.conn.sendRequest("shutdown"));
  e.conn.sendNotification("exit");
  await timed("process exit after exit notification", () => e.exited);
  log("done");
}

module.exports = { activate, deactivate() {} };
