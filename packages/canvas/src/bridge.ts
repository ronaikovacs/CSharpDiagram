// Host ↔ canvas messages (diagram-contract 7): document version, current model, provisional state.
import type { CanvasEdit, CanvasMessage, Diagnostic, DiagramModel, HostMessage, ThemeKind } from "@csd/contract";
import type { Provisional } from "./render.js";

/** What a host message changed, for the canvas to act on. */
export interface Received {
  redraw: boolean;
  /** A new model arrived (with or without a diagram). */
  modelChanged?: boolean;
  select?: string[];
  /** Ids changed by the last edit (7.1 `renamed`, D-110): old → new. */
  renamed?: Map<string, string>;
  theme?: ThemeKind;
}

export class MessageBridge {
  documentVersion = 0;
  model: DiagramModel | undefined;
  diagnostics: Diagnostic[] = [];
  /** True when the last `model` message had no model: the old one is shown greyed out (7.1). */
  greyed = false;
  /** Geometry shown until the edit's result (or rejection) arrives (5.3). */
  provisional: Provisional | undefined;
  /** The message of the last `editRejected`, until the next model. */
  rejection: string | undefined;

  constructor(private readonly post: (message: CanvasMessage) => void) {}

  receive(message: HostMessage): Received {
    switch (message.type) {
      case "model":
        this.documentVersion = message.documentVersion;
        this.diagnostics = message.diagnostics;
        this.provisional = undefined;
        this.rejection = undefined;
        if (message.model !== undefined) {
          this.model = message.model;
          this.greyed = false;
        } else {
          this.greyed = this.model !== undefined;
        }

        return { redraw: true, modelChanged: true };
      case "editRejected":
        this.provisional = undefined;
        this.rejection = message.message ?? (message.reason === "stale" ? "The diagram changed; try again." : "The change could not be applied.");
        return { redraw: true };
      case "select":
        return { redraw: true, select: message.ids };
      case "theme":
        return { redraw: false, theme: message.kind };
      case "renamed":
        return { redraw: true, renamed: new Map(message.ids.map((r) => [r.from, r.to])) };
    }
  }

  /** Sends an edit for the model the canvas is showing and keeps `provisional` until the answer. */
  sendEdit(edit: CanvasEdit, provisional?: Provisional): void {
    this.provisional = provisional;
    this.post({ type: "edit", documentVersion: this.documentVersion, edit });
  }

  send(message: CanvasMessage): void {
    this.post(message);
  }

  /** Errors to show on the canvas: the rejection, else error diagnostics while greyed out or without a model. */
  status(): string | undefined {
    if (this.rejection !== undefined) {
      return this.rejection;
    }

    const errors = this.diagnostics.filter((d) => d.severity === "error");
    if (errors.length === 0 || (this.model !== undefined && !this.greyed)) {
      return undefined;
    }

    const shown = errors.slice(0, 3).map((d) => `${d.range.start.line + 1}:${d.range.start.character + 1} ${d.code} ${d.message}`);
    return [`${errors.length} error${errors.length === 1 ? "" : "s"} in the text`, ...shown].join("\n");
  }
}
