// DiagnosticsPublisher: the Problems panel for every open `.csd` document (ADR 0008, D-54). Thin adapter around
// ProblemsScheduler (D-53).
import type { Diagnostic as CsdDiagnostic } from "@csd/contract";
import * as vscode from "vscode";
import type { SessionEngine } from "./diagramSession";
import { ProblemsScheduler, problemSeverity, type ProblemDocument } from "./problems";

export class DiagnosticsPublisher implements vscode.Disposable {
  private readonly collection = vscode.languages.createDiagnosticCollection("csd");
  private readonly scheduler: ProblemsScheduler;
  private readonly subscriptions: vscode.Disposable[];

  constructor(engine: SessionEngine, log: (line: string) => void) {
    this.scheduler = new ProblemsScheduler({
      render: (params) => engine.render(params),
      set: (uri, diagnostics) => this.collection.set(vscode.Uri.parse(uri), diagnostics.map(toVsCode)),
      clear: (uri) => this.collection.delete(vscode.Uri.parse(uri)),
      log,
    });
    this.subscriptions = [
      vscode.workspace.onDidOpenTextDocument((d) => isCsd(d) && void this.scheduler.opened(adapt(d))),
      vscode.workspace.onDidChangeTextDocument((e) => isCsd(e.document) && e.contentChanges.length > 0 && this.scheduler.changed(adapt(e.document))),
      vscode.workspace.onDidCloseTextDocument((d) => isCsd(d) && this.scheduler.closed(d.uri.toString())),
    ];
    this.refreshAll();
  }

  /** Renders every open `.csd` document again (start, runtime Retry, Restart Engine). */
  refreshAll(): void {
    vscode.workspace.textDocuments.filter(isCsd).forEach((d) => void this.scheduler.opened(adapt(d)));
  }

  dispose(): void {
    this.subscriptions.forEach((s) => s.dispose());
    this.scheduler.dispose();
    this.collection.dispose();
  }
}

/** Schemes of documents the user edits; compare views and read-only copies (git, vfs) get no problems. */
const SCHEMES = new Set(["file", "untitled", "vscode-remote"]);

/** By extension, not language id: users may map `*.csd` to `csharp` (D-61). */
export function isCsd(document: vscode.TextDocument): boolean {
  return SCHEMES.has(document.uri.scheme) && document.uri.path.toLowerCase().endsWith(".csd");
}

function adapt(document: vscode.TextDocument): ProblemDocument {
  return { uri: document.uri.toString(), version: () => document.version, text: () => document.getText() };
}

function toVsCode(d: CsdDiagnostic): vscode.Diagnostic {
  const range = new vscode.Range(d.range.start.line, d.range.start.character, d.range.end.line, d.range.end.character);
  const diagnostic = new vscode.Diagnostic(range, d.message, problemSeverity(d.severity) as vscode.DiagnosticSeverity);
  diagnostic.code = d.code;
  diagnostic.source = "csd";
  return diagnostic;
}
