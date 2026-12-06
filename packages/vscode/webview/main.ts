// Webview entry (D-57): the canvas, wired to the extension through acquireVsCodeApi. Bundled into dist/webview.js.
import { createCanvas } from "@csd/canvas";
import type { CanvasMessage, HostMessage, ThemeKind } from "@csd/contract";

interface VsCodeApi {
  postMessage(message: CanvasMessage): void;
}

declare function acquireVsCodeApi(): VsCodeApi;

const vscode = acquireVsCodeApi();
const element = document.getElementById("csd");
if (element !== null) {
  const theme = document.body.dataset.theme as ThemeKind | undefined;
  const canvas = createCanvas(element, (message) => vscode.postMessage(message), theme === undefined ? {} : { theme });
  window.addEventListener("message", (event: MessageEvent<HostMessage>) => canvas.receive(event.data));
}
