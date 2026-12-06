// @csd/canvas: draws a DiagramModel as SVG and turns gestures into canvas edits (docs/plan/07-module-canvas.md).
// No import from `vscode`: the same bundle runs in a VS Code webview, in WebView2 and in a plain page.
import { ProtocolVersion } from "@csd/contract";

export { createCanvas, type Canvas, type CanvasOptions } from "./canvas.js";
export { DEFAULT_METRICS, renderModel, type RenderView } from "./render.js";
export { toMarkup } from "./svg.js";

/** Returns the contract version this canvas build speaks. */
export function canvasProtocolVersion(): string {
  return ProtocolVersion.current;
}
