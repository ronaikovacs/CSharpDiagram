// Problems for open `.csd` documents (D-54): every open document is rendered on its own (debounced) and its engine
// diagnostics go to the Problems panel. No `vscode` import (D-53); diagnostics.ts adapts it.
import type { Diagnostic, DiagnosticSeverity, RenderParams, RenderResult, TextMetrics } from "@csd/contract";
import { RENDER_DEBOUNCE_MS } from "./diagramSession";

/** Metrics for renders that need ids or diagnostics only (neither depends on text metrics). */
export const LOOKUP_METRICS: TextMetrics = { fontFamily: "monospace", fontSize: 11, charWidth: 6.05, lineHeight: 16, padding: 8 };

/** `vscode.DiagnosticSeverity` values. */
export const ProblemSeverity = { Error: 0, Warning: 1, Information: 2 } as const;
export type ProblemSeverity = (typeof ProblemSeverity)[keyof typeof ProblemSeverity];

export function problemSeverity(severity: DiagnosticSeverity): ProblemSeverity {
  switch (severity) {
    case "error":
      return ProblemSeverity.Error;
    case "warning":
      return ProblemSeverity.Warning;
    default:
      return ProblemSeverity.Information;
  }
}

export interface ProblemDocument {
  uri: string;
  version(): number;
  text(): string;
}

export interface ProblemPorts {
  render(params: RenderParams): Promise<RenderResult>;
  /** Replaces the document's problems. */
  set(uri: string, diagnostics: Diagnostic[]): void;
  /** Removes the document's problems. */
  clear(uri: string): void;
  log(line: string): void;
  debounceMs?: number;
}

export class ProblemsScheduler {
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();
  /** Last requested version per open document; a result for an older version is dropped. */
  private readonly requested = new Map<string, number>();

  constructor(private readonly ports: ProblemPorts) {}

  /** A document was opened (or is open at start): render at once. */
  opened(document: ProblemDocument): Promise<void> {
    return this.render(document);
  }

  /** The text changed: render after the debounce (D-59). */
  changed(document: ProblemDocument): void {
    clearTimeout(this.timers.get(document.uri));
    this.timers.set(
      document.uri,
      setTimeout(() => {
        this.timers.delete(document.uri);
        void this.render(document);
      }, this.ports.debounceMs ?? RENDER_DEBOUNCE_MS),
    );
  }

  closed(uri: string): void {
    clearTimeout(this.timers.get(uri));
    this.timers.delete(uri);
    this.requested.delete(uri);
    this.ports.clear(uri);
  }

  dispose(): void {
    this.timers.forEach((timer) => clearTimeout(timer));
    this.timers.clear();
    this.requested.clear();
  }

  private async render(document: ProblemDocument): Promise<void> {
    const version = document.version();
    this.requested.set(document.uri, version);
    try {
      const result = await this.ports.render({ uri: document.uri, documentVersion: version, text: document.text(), metrics: LOOKUP_METRICS });
      if (this.requested.get(document.uri) === version) {
        this.ports.set(document.uri, result.diagnostics);
      }
    } catch (error) {
      // Keep the last problems; the diagram shows the engine state, the output channel the details.
      this.ports.log(`diagnostics for ${document.uri} failed: ${error instanceof Error ? error.message : String(error)}`);
    }
  }
}
