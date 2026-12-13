// DiagramSession: the Mediator between one canvas and the engine for one document (diagram-contract 2.1–2.3).
// No `vscode` import (D-53): the document, the engine and the webview come in as ports.
import { CancellationTokenSource, type CancellationToken } from "vscode-jsonrpc/node";
import {
  ErrorCodes,
  type CanvasEdit,
  type CanvasMessage,
  type Diagnostic,
  type DiagramModel,
  type EditResult,
  type EditSettings,
  type ExportFormat,
  type HostMessage,
  type ModelMessage,
  type Range,
  type RenderParams,
  type RenderResult,
  type TextEdit,
  type TextMetrics,
  type ThemeKind,
  type EditParams,
} from "@csd/contract";

/** The document as the session sees it (Adapter over vscode.TextDocument). */
export interface SessionDocument {
  readonly uri: string;
  version(): number;
  text(): string;
  /** Applies all edits as one change, so one undo step undoes them (2.3 step 5). */
  applyEdits(edits: TextEdit[]): PromiseLike<boolean>;
}

export interface SessionEngine {
  render(params: RenderParams, token?: CancellationToken): Promise<RenderResult>;
  edit(params: EditParams): Promise<EditResult>;
}

export interface SessionPorts {
  document: SessionDocument;
  engine: SessionEngine;
  post(message: HostMessage): void;
  settings(): EditSettings;
  openAsCode(range?: Range): void;
  export(format: ExportFormat): void;
  /** T-0112: offer the named types found in the workspace and add the chosen ones. */
  pullIn(names: readonly string[]): void;
  log(line: string): void;
  /** Debounce of renders after a text change (D-59); tests set 0. */
  debounceMs?: number;
}

export const RENDER_DEBOUNCE_MS = 150;

const engineCodes = new Set<number>([ErrorCodes.invalidEdit, ErrorCodes.unreadableText]);

export class DiagramSession {
  private metrics: TextMetrics | undefined;
  private themeKind: ThemeKind | undefined;
  private lastModel: DiagramModel | undefined;
  private lastMessage: ModelMessage | undefined;
  private pendingSelect: string[] | undefined;
  private timer: ReturnType<typeof setTimeout> | undefined;
  private renderSeq = 0;
  private renderCancel: CancellationTokenSource | undefined;
  private disposed = false;

  constructor(private readonly ports: SessionPorts) {}

  /** The metrics the canvas reported, if it has (Export as SVG uses them, D-80). */
  get textMetrics(): TextMetrics | undefined {
    return this.metrics;
  }

  /** The last model the engine could build (Reveal in Diagram looks things up in it). */
  get model(): DiagramModel | undefined {
    return this.lastModel;
  }

  async receive(message: CanvasMessage): Promise<void> {
    switch (message.type) {
      case "ready":
        // A reloaded webview sends ready again: hold selections until it has a model.
        this.lastMessage = undefined;
        this.metrics = message.metrics;
        if (this.themeKind !== undefined) {
          this.post({ type: "theme", kind: this.themeKind });
        }

        await this.render();
        return;
      case "metricsChanged":
        this.metrics = message.metrics;
        await this.render();
        return;
      case "edit":
        await this.edit(message.documentVersion, message.edit);
        return;
      case "openAsCode":
        this.ports.openAsCode(message.range);
        return;
      case "export":
        this.ports.export(message.format);
        return;
      case "pullIn": {
        const names = this.lastModel?.boxes.find((b) => b.id === message.box)?.references ?? [];
        if (names.length > 0) {
          this.ports.pullIn(names);
        }

        return;
      }
    }
  }

  /** The text changed (typing, undo, an applied edit): render again after a short pause (2.2, D-59). */
  documentChanged(): void {
    if (this.metrics === undefined || this.disposed) {
      return;
    }

    clearTimeout(this.timer);
    this.timer = setTimeout(() => void this.render(), this.ports.debounceMs ?? RENDER_DEBOUNCE_MS);
  }

  /** Select elements (Reveal in Diagram); waits for the first model if the canvas is not ready yet. */
  select(ids: string[]): void {
    if (this.lastMessage === undefined) {
      this.pendingSelect = ids;
    } else {
      this.post({ type: "select", ids });
    }
  }

  theme(kind: ThemeKind): void {
    this.themeKind = kind;
    if (this.metrics !== undefined) {
      this.post({ type: "theme", kind });
    }
  }

  dispose(): void {
    this.disposed = true;
    clearTimeout(this.timer);
    this.renderCancel?.cancel();
  }

  /** Renders the current text and sends `model`; a result older than a later request or the document is dropped. */
  async render(): Promise<void> {
    clearTimeout(this.timer);
    const metrics = this.metrics;
    if (metrics === undefined || this.disposed) {
      return;
    }

    const { document } = this.ports;
    const seq = ++this.renderSeq;
    // An obsolete render is cancelled (diagram-contract 6.1); its result would be dropped anyway.
    this.renderCancel?.cancel();
    const cancel = (this.renderCancel = new CancellationTokenSource());
    const documentVersion = document.version();
    let message: ModelMessage;
    try {
      const result = await this.ports.engine.render({ uri: document.uri, documentVersion, text: document.text(), metrics }, cancel.token);
      message = { type: "model", documentVersion: result.documentVersion, diagnostics: result.diagnostics, ...(result.model !== undefined ? { model: result.model } : {}) };
    } catch (error) {
      if (seq !== this.renderSeq) {
        return;
      }

      this.ports.log(`render failed: ${describe(error)}`);
      message = { type: "model", documentVersion, diagnostics: [hostDiagnostic(describe(error))] };
    } finally {
      cancel.dispose();
    }

    if (seq !== this.renderSeq || document.version() !== documentVersion || this.disposed) {
      return;
    }

    if (message.model !== undefined) {
      this.lastModel = message.model;
    }

    this.lastMessage = message;
    this.post(message);
    if (this.pendingSelect !== undefined) {
      this.post({ type: "select", ids: this.pendingSelect });
      this.pendingSelect = undefined;
    }
  }

  /** T-0111: *CSD: Arrange All* from the Command Palette, as if the canvas had sent `arrange`. */
  async arrangeAll(): Promise<void> {
    await this.edit(this.ports.document.version(), { kind: "arrange" });
  }

  private async edit(documentVersion: number, edit: CanvasEdit): Promise<void> {
    const { document } = this.ports;
    const metrics = this.metrics;
    if (metrics === undefined || documentVersion !== document.version()) {
      await this.reject("stale");
      return;
    }

    let result: EditResult;
    try {
      result = await this.ports.engine.edit({ uri: document.uri, documentVersion, text: document.text(), metrics, edit, settings: this.ports.settings() });
    } catch (error) {
      const code = (error as { code?: unknown }).code;
      if (typeof code !== "number" || !engineCodes.has(code)) {
        this.ports.log(`edit failed: ${describe(error)}`);
      }

      this.post({ type: "editRejected", reason: "invalid", message: describe(error) });
      return;
    }

    if (document.version() !== documentVersion) {
      // The text changed while the engine worked: these edits belong to the old text.
      await this.reject("stale");
      return;
    }

    if (result.edits.length === 0) {
      // Nothing changes, so no document change and no new model follows: send the current one again (2.3 step 7, P-03).
      await this.resend();
      return;
    }

    if (result.renamed !== undefined && result.renamed.length > 0) {
      // D-110: before the new model, so the canvas keeps the renamed selection.
      this.post({ type: "renamed", ids: result.renamed });
    }

    if (!(await document.applyEdits(result.edits))) {
      this.post({ type: "editRejected", reason: "invalid", message: "The edit could not be applied to the document." });
      await this.resend();
      return;
    }

    if (result.added !== undefined && result.added.length > 0) {
      // D-156: new members are selected once the text has them; the canvas keeps the ids when the new model arrives.
      this.post({ type: "select", ids: result.added });
    }

    // Applied: the document change triggers documentChanged, which delivers the new model (2.3 step 6).
  }

  private async reject(reason: "stale"): Promise<void> {
    this.post({ type: "editRejected", reason });
    await this.render();
  }

  private async resend(): Promise<void> {
    if (this.lastMessage !== undefined && this.lastMessage.documentVersion === this.ports.document.version()) {
      this.post(this.lastMessage);
    } else {
      await this.render();
    }
  }

  private post(message: HostMessage): void {
    if (!this.disposed) {
      this.ports.post(message);
    }
  }
}

const ZERO: Range = { start: { line: 0, character: 0 }, end: { line: 0, character: 0 } };

/** A problem of the host itself (no runtime, engine down), shown by the canvas like a text error. */
function hostDiagnostic(message: string): Diagnostic {
  return { range: ZERO, severity: "error", code: "CSD-HOST", message };
}

function describe(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}
