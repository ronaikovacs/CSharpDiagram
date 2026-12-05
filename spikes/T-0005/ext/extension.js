// T-0005 spike: what reaches a custom text editor's webview when files are dragged onto it.
const vscode = require("vscode");
const fs = require("fs");
const path = require("path");

let logFile;
function log(entry) {
  const line = JSON.stringify({ time: new Date().toISOString(), ...entry });
  fs.appendFileSync(logFile, line + "\n");
  out.appendLine(line);
}
let out;

function activate(context) {
  out = vscode.window.createOutputChannel("T5 drop");
  const ws = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath ?? context.extensionPath;
  logFile = path.join(ws, "drop-log.jsonl");
  log({ event: "activate", vscode: vscode.version, platform: process.platform });

  context.subscriptions.push(
    vscode.window.registerCustomEditorProvider("t5.diagram", {
      resolveCustomTextEditor(document, panel) {
        panel.webview.options = { enableScripts: true };
        panel.webview.html = html();
        panel.webview.onDidReceiveMessage((m) => log({ event: "webview", doc: path.basename(document.uri.fsPath), ...m }));
        log({ event: "resolve", doc: document.uri.fsPath });
      },
    }),
    // Alternative API: only for text editors. Logs if it is ever called (it should not be for the custom editor).
    vscode.languages.registerDocumentDropEditProvider({ language: "t5drop" }, {
      provideDocumentDropEdits(document, position, dataTransfer) {
        const types = [];
        dataTransfer.forEach((item, mime) => types.push(mime));
        log({ event: "documentDropEditProvider", doc: path.basename(document.uri.fsPath), position, types });
        return undefined;
      },
    }),
  );
}

function html() {
  return `<!doctype html><html><head><style>
    body { font: 13px sans-serif; margin: 0; height: 100vh; background: #f4f7fb; }
    #zone { position: absolute; inset: 20px; border: 2px dashed #889; display: flex; align-items: center; justify-content: center; flex-direction: column; }
    #zone.over { background: #dde8ff; }
    pre { max-width: 90%; white-space: pre-wrap; font-size: 11px; }
  </style></head><body>
  <div id="zone"><h2>T-0005 drop zone</h2><div>Drag .cs files or folders here (with and without Shift).</div><pre id="last"></pre></div>
  <script>
    const vscode = acquireVsCodeApi();
    const zone = document.getElementById("zone");
    let overCount = 0, enterCount = 0;
    const mods = (e) => ({ shift: e.shiftKey, ctrl: e.ctrlKey, alt: e.altKey, meta: e.metaKey });
    zone.addEventListener("dragenter", (e) => {
      e.preventDefault(); enterCount++; zone.classList.add("over");
      vscode.postMessage({ type: "dragenter", types: [...e.dataTransfer.types], ...mods(e) });
    });
    zone.addEventListener("dragover", (e) => { e.preventDefault(); overCount++; e.dataTransfer.dropEffect = "copy"; });
    zone.addEventListener("dragleave", () => zone.classList.remove("over"));
    zone.addEventListener("drop", (e) => {
      e.preventDefault(); zone.classList.remove("over");
      const data = {};
      for (const t of e.dataTransfer.types) { try { data[t] = e.dataTransfer.getData(t); } catch (err) { data[t] = "ERR " + err; } }
      const files = [...e.dataTransfer.files].map(f => ({ name: f.name, size: f.size, type: f.type, path: f.path }));
      const msg = { type: "drop", x: e.clientX, y: e.clientY, ...mods(e), types: [...e.dataTransfer.types], data, files, overCount, enterCount };
      document.getElementById("last").textContent = JSON.stringify(msg, null, 1);
      vscode.postMessage(msg);
      overCount = 0;
    });
  </script></body></html>`;
}

module.exports = { activate, deactivate() {} };
