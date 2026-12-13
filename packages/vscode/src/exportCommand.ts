// Export as SVG (T-0056) and as Mermaid (T-0115): thin vscode adapters around `diagram/export` and the pure helpers in svgExport.ts.
import type { ExportParams, ExportResult, TextMetrics } from "@csd/contract";
import * as vscode from "vscode";
import { activeCsdText, asUri, failureHandler } from "./commandSupport";
import { exportMetrics, mermaidName, svgName } from "./svgExport";

export interface ExportEngine {
  export(params: ExportParams): Promise<ExportResult>;
}

export function registerExportCommand(
  engine: ExportEngine,
  activeDiagram: () => vscode.Uri | undefined,
  metricsOf: (uri: vscode.Uri) => (TextMetrics | undefined)[],
  log: (line: string) => void,
): vscode.Disposable {
  // The canvas menu and the title bar pass the diagram (the title bar also an editor context, ignored);
  // tests pass a Uri as second argument, the file to write (no save dialog or choice).
  return vscode.Disposable.from(
    vscode.commands.registerCommand("csd.exportSvg", (uri?: unknown, saveAs?: unknown) =>
      exportSvg(engine, asUri(uri) ?? activeDiagram() ?? activeCsdText(), metricsOf, asUri(saveAs)).catch(failureHandler("Export as SVG", log)),
    ),
    vscode.commands.registerCommand("csd.exportMermaid", (uri?: unknown, saveAs?: unknown) =>
      exportMermaid(engine, asUri(uri) ?? activeDiagram() ?? activeCsdText(), metricsOf, asUri(saveAs)).catch(failureHandler("Export as Mermaid", log)),
    ),
  );
}

/** T-0115: a Mermaid `classDiagram`, saved as a `.mmd` file or copied to the clipboard (D-198). */
async function exportMermaid(
  engine: ExportEngine,
  uri: vscode.Uri | undefined,
  metricsOf: (uri: vscode.Uri) => (TextMetrics | undefined)[],
  saveAs: vscode.Uri | undefined,
): Promise<void> {
  if (uri === undefined) {
    void vscode.window.showInformationMessage("CSD: open a diagram to export it.");
    return;
  }

  const document = await vscode.workspace.openTextDocument(uri);
  const result = await engine.export({ uri: uri.toString(), text: document.getText(), metrics: exportMetrics(metricsOf(uri)), format: "mermaid" });
  const choice =
    saveAs === undefined
      ? await vscode.window.showQuickPick(
          [
            { label: "Save as .mmd file…", save: true },
            { label: "Copy to clipboard", save: false },
          ],
          { title: "Export as Mermaid" },
        )
      : { save: true };
  if (choice === undefined) {
    return;
  }

  if (!choice.save) {
    await vscode.env.clipboard.writeText(result.content);
    void vscode.window.showInformationMessage("CSD: Mermaid diagram copied to the clipboard.");
    return;
  }

  const target = saveAs ?? (await vscode.window.showSaveDialog({ ...defaultTarget(uri, mermaidName), filters: { Mermaid: ["mmd"] }, title: "Export as Mermaid" }));
  if (target === undefined) {
    return;
  }

  await vscode.workspace.fs.writeFile(target, new TextEncoder().encode(result.content));
  void vscode.window.showInformationMessage(`CSD: exported ${vscode.workspace.asRelativePath(target)}.`);
}

async function exportSvg(
  engine: ExportEngine,
  uri: vscode.Uri | undefined,
  metricsOf: (uri: vscode.Uri) => (TextMetrics | undefined)[],
  saveAs: vscode.Uri | undefined,
): Promise<void> {
  if (uri === undefined) {
    void vscode.window.showInformationMessage("CSD: open a diagram to export it.");
    return;
  }

  // The open document's text, so unsaved changes are exported as shown.
  const document = await vscode.workspace.openTextDocument(uri);
  const result = await engine.export({ uri: uri.toString(), text: document.getText(), metrics: exportMetrics(metricsOf(uri)), format: "svg" });
  const target = saveAs ?? (await vscode.window.showSaveDialog({ ...defaultTarget(uri), filters: { SVG: ["svg"] }, title: "Export as SVG" }));
  if (target === undefined) {
    return;
  }

  await vscode.workspace.fs.writeFile(target, new TextEncoder().encode(result.content));
  void vscode.window.showInformationMessage(`CSD: exported ${vscode.workspace.asRelativePath(target)}.`);
}

/** `<name>.svg` (or `.mmd`) next to the diagram (D-82, D-198); an untitled diagram suggests the first workspace folder. */
function defaultTarget(uri: vscode.Uri, nameOf: (csdName: string) => string = svgName): { defaultUri?: vscode.Uri } {
  const name = nameOf(uri.path.split("/").pop() ?? "diagram.csd");
  if (uri.scheme === "file") {
    return { defaultUri: vscode.Uri.joinPath(uri, "..", name) };
  }

  const folder = vscode.workspace.workspaceFolders?.[0]?.uri;
  return folder === undefined ? {} : { defaultUri: vscode.Uri.joinPath(folder, name) };
}
