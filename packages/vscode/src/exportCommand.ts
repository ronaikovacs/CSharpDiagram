// Export as SVG (T-0056): thin vscode adapter around `diagram/export` and the pure helpers in svgExport.ts.
import type { ExportParams, ExportResult, TextMetrics } from "@csd/contract";
import * as vscode from "vscode";
import { EngineUnavailableError } from "./engineClient";
import { exportMetrics, svgName } from "./svgExport";

export interface ExportEngine {
  export(params: ExportParams): Promise<ExportResult>;
}

export function registerExportCommand(
  engine: ExportEngine,
  activeDiagram: () => vscode.Uri | undefined,
  metricsOf: (uri: vscode.Uri) => (TextMetrics | undefined)[],
  log: (line: string) => void,
): vscode.Disposable {
  // The canvas menu and the title bar pass the diagram; tests pass a second argument, the file to write (no save dialog).
  return vscode.commands.registerCommand(
    "csd.exportSvg",
    (uri?: vscode.Uri, saveAs?: vscode.Uri) =>
      exportSvg(
        engine,
        uri ?? activeDiagram() ?? activeCsdText(),
        metricsOf,
        saveAs,
      ).catch((error: unknown) => {
        const message = error instanceof Error ? error.message : String(error);
        log(`Export as SVG failed: ${message}`);
        // The restart limit has its own message with Restart Engine (D-55); the runtime lookup shows its own too.
        if (!(
          error instanceof EngineUnavailableError && error.reason !== "stopped"
        )) {
          void vscode.window.showErrorMessage(
            `CSD: Export as SVG failed: ${message}`,
          );
        }
      }),
  );
}

function activeCsdText(): vscode.Uri | undefined {
  const uri = vscode.window.activeTextEditor?.document.uri;
  return uri !== undefined && uri.path.toLowerCase().endsWith(".csd")
    ? uri
    : undefined;
}

async function exportSvg(
  engine: ExportEngine,
  uri: vscode.Uri | undefined,
  metricsOf: (uri: vscode.Uri) => (TextMetrics | undefined)[],
  saveAs: vscode.Uri | undefined,
): Promise<void> {
  if (uri === undefined) {
    void vscode.window.showInformationMessage(
      "CSD: open a diagram to export it.",
    );
    return;
  }

  // The open document's text, so unsaved changes are exported as shown.
  const document = await vscode.workspace.openTextDocument(uri);
  const result = await engine.export({
    uri: uri.toString(),
    text: document.getText(),
    metrics: exportMetrics(metricsOf(uri)),
    format: "svg",
  });
  const target =
    saveAs ??
    (await vscode.window.showSaveDialog({
      defaultUri: vscode.Uri.joinPath(
        uri,
        "..",
        svgName(uri.path.split("/").pop() ?? "diagram.csd"),
      ),
      filters: { SVG: ["svg"] },
      title: "Export as SVG",
    }));
  if (target === undefined) {
    return;
  }

  await vscode.workspace.fs.writeFile(
    target,
    new TextEncoder().encode(result.content),
  );
  void vscode.window.showInformationMessage(
    `CSD: exported ${vscode.workspace.asRelativePath(target)}.`,
  );
}
