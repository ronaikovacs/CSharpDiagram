// Dev harness (diagram-contract 10): shows the AbstractFactory engine model and logs the canvas messages.
// There is no engine here, so edits are logged and answered with `editRejected`.
import type { CanvasMessage, RenderResult } from "@csd/contract";
import fixture from "../../../tests/fixtures/AbstractFactory.engine.model.json";
import { createCanvas } from "../src/index";

const log = document.getElementById("log")!;
const result = fixture as unknown as RenderResult;

function write(message: CanvasMessage): void {
  const line = document.createElement("div");
  line.textContent = JSON.stringify(message);
  log.prepend(line);
}

const canvas = createCanvas(document.getElementById("canvas")!, (message) => {
  write(message);
  if (message.type === "ready") {
    canvas.receive({ type: "model", documentVersion: 1, diagnostics: result.diagnostics, ...(result.model ? { model: result.model } : {}) });
  } else if (message.type === "edit") {
    setTimeout(() => canvas.receive({ type: "editRejected", reason: "invalid", message: "Dev harness: no engine, edit logged below." }), 600);
  }
});

const theme = document.getElementById("theme") as HTMLSelectElement;
theme.addEventListener("change", () => canvas.receive({ type: "theme", kind: theme.value as "light" | "dark" | "highContrast" }));
