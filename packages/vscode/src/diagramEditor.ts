// DiagramEditorProvider: the custom text editor `csd.diagram`. One DiagramSession per panel; this file is the thin VS Code
// adapter around it (D-53): webview HTML and CSP (D-57), document events, theme, Open as Code, Reveal in Diagram.
import { randomBytes } from "node:crypto";
import type { CanvasMessage, HostMessage, Position, Range, TextEdit, TextMetrics, ThemeKind } from "@csd/contract";
import * as vscode from "vscode";
import { DiagramSession, type SessionEngine } from "./diagramSession";
import { LOOKUP_METRICS } from "./problems";
import { elementAt } from "./reveal";
import { readEditSettings } from "./settings";

export const VIEW_TYPE = "csd.diagram";

export class DiagramEditorProvider implements vscode.CustomTextEditorProvider, vscode.Disposable {
  private readonly sessions = new Map<string, Set<DiagramSession>>();
  /** Messages sent to the canvas per document, kept only for the integration tests (T-0047). */
  private readonly sent = new Map<string, HostMessage[]>();

  constructor(
    private readonly extensionUri: vscode.Uri,
    private readonly engine: SessionEngine,
    private readonly log: (line: string) => void,
    private readonly recordMessages = false,
  ) {}

  /** The open sessions of a document (integration tests). */
  sessionsOf(uri: vscode.Uri): DiagramSession[] {
    return [...(this.sessions.get(uri.toString()) ?? [])];
  }

  /** The metrics each open canvas of a document reported (Export as SVG, D-80). */
  metricsOf(uri: vscode.Uri): (TextMetrics | undefined)[] {
    return this.sessionsOf(uri).map((s) => s.textMetrics);
  }

  /** Messages sent to the canvas of a document, if recording is on (integration tests). */
  sentTo(uri: vscode.Uri): HostMessage[] {
    return this.sent.get(uri.toString()) ?? [];
  }

  /** Every open session (Retry of the runtime and Restart Engine render them all again). */
  renderAll(): void {
    for (const sessions of this.sessions.values()) {
      sessions.forEach((s) => void s.render());
    }
  }

  resolveCustomTextEditor(document: vscode.TextDocument, panel: vscode.WebviewPanel): void {
    const webview = panel.webview;
    const dist = vscode.Uri.joinPath(this.extensionUri, "dist");
    webview.options = { enableScripts: true, localResourceRoots: [dist] };
    webview.html = html(webview, vscode.Uri.joinPath(dist, "webview.js"), themeKind(vscode.window.activeColorTheme.kind));

    const key = document.uri.toString();
    const session = new DiagramSession({
      document: {
        uri: key,
        version: () => document.version,
        text: () => document.getText(),
        applyEdits: (edits) => vscode.workspace.applyEdit(workspaceEdit(document.uri, edits)),
      },
      engine: this.engine,
      post: (message) => {
        if (this.recordMessages) {
          this.sent.set(key, [...this.sentTo(document.uri), message]);
        }

        void webview.postMessage(message);
      },
      settings: () => {
        const config = vscode.workspace.getConfiguration("csd", document.uri);
        return readEditSettings(
          (k) => config.get(k),
          (k) => {
            const i = config.inspect(k);
            return i?.globalValue !== undefined || i?.workspaceValue !== undefined || i?.workspaceFolderValue !== undefined;
          },
        );
      },
      openAsCode: (range) => void openAsCode(document.uri, range),
      export: (format) => void vscode.commands.executeCommand(format === "mermaid" ? "csd.exportMermaid" : "csd.exportSvg", document.uri),
      pullIn: (names) => void vscode.commands.executeCommand("csd.pullIn", document.uri, names),
      log: this.log,
    });
    session.theme(themeKind(vscode.window.activeColorTheme.kind));

    const sessions = this.sessions.get(key) ?? new Set();
    sessions.add(session);
    this.sessions.set(key, sessions);

    const subscriptions = [
      vscode.workspace.onDidChangeTextDocument((e) => {
        if (e.document === document && e.contentChanges.length > 0) {
          session.documentChanged();
        }
      }),
      vscode.window.onDidChangeActiveColorTheme((theme) => session.theme(themeKind(theme.kind))),
      webview.onDidReceiveMessage((message: CanvasMessage) =>
        session.receive(message).catch((error: unknown) => this.log(`message ${message.type} failed: ${String(error)}`)),
      ),
    ];
    panel.onDidDispose(() => {
      subscriptions.forEach((s) => s.dispose());
      session.dispose();
      sessions.delete(session);
      if (sessions.size === 0) {
        this.sessions.delete(key);
      }
    });
  }

  /** Reveal in Diagram (D-56): open the document as a diagram and select the element at the position. */
  async reveal(document: vscode.TextDocument, position: Position): Promise<void> {
    const result = await this.engine.render({ uri: document.uri.toString(), documentVersion: document.version, text: document.getText(), metrics: LOOKUP_METRICS });
    const id = result.model === undefined ? undefined : elementAt(result.model, position);
    await vscode.commands.executeCommand("vscode.openWith", document.uri, VIEW_TYPE);
    if (id !== undefined) {
      this.sessions.get(document.uri.toString())?.forEach((s) => s.select([id]));
    }
  }

  dispose(): void {
    for (const sessions of this.sessions.values()) {
      sessions.forEach((s) => s.dispose());
    }

    this.sessions.clear();
  }
}

/** Reopen the document in the text editor, optionally selecting a range (diagram-contract 7.2 `openAsCode`). */
export async function openAsCode(uri: vscode.Uri, range?: Range): Promise<void> {
  await vscode.commands.executeCommand("vscode.openWith", uri, "default");
  const editor = vscode.window.visibleTextEditors.find((e) => e.document.uri.toString() === uri.toString());
  if (editor !== undefined && range !== undefined) {
    const r = toRange(range);
    editor.selection = new vscode.Selection(r.start, r.end);
    editor.revealRange(r, vscode.TextEditorRevealType.InCenterIfOutsideViewport);
  }
}

export function themeKind(kind: vscode.ColorThemeKind): ThemeKind {
  switch (kind) {
    case vscode.ColorThemeKind.Light:
      return "light";
    case vscode.ColorThemeKind.Dark:
      return "dark";
    default:
      return "highContrast";
  }
}

function workspaceEdit(uri: vscode.Uri, edits: TextEdit[]): vscode.WorkspaceEdit {
  const edit = new vscode.WorkspaceEdit();
  for (const e of edits) {
    edit.replace(uri, toRange(e.range), e.newText);
  }

  return edit;
}

function toRange(range: Range): vscode.Range {
  return new vscode.Range(range.start.line, range.start.character, range.end.line, range.end.character);
}

function html(webview: vscode.Webview, script: vscode.Uri, theme: ThemeKind): string {
  const nonce = randomBytes(16).toString("base64");
  const csp = [
    "default-src 'none'",
    `img-src ${webview.cspSource} data:`,
    // The canvas injects its stylesheet and positions menus with inline styles (D-57).
    `style-src ${webview.cspSource} 'unsafe-inline'`,
    `font-src ${webview.cspSource}`,
    `script-src 'nonce-${nonce}'`,
  ].join("; ");
  return `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta http-equiv="Content-Security-Policy" content="${csp}">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <style>html, body { height: 100%; margin: 0; padding: 0; overflow: hidden; } #csd { height: 100vh; }</style>
</head>
<body data-theme="${theme}">
  <div id="csd"></div>
  <script nonce="${nonce}" src="${webview.asWebviewUri(script).toString()}"></script>
</body>
</html>`;
}
