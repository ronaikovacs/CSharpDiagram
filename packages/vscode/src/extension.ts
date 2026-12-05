// Placeholder. Module 08 (VS Code extension) implements the host (docs/plan/08-module-vscode.md).
import * as vscode from "vscode";
import { ProtocolVersion } from "@csd/contract";

const notImplemented = (feature: string) => () =>
  vscode.window.showInformationMessage(`CSD: ${feature} is not implemented yet.`);

export function activate(context: vscode.ExtensionContext): void {
  context.subscriptions.push(
    vscode.window.registerCustomEditorProvider("csd.diagram", new PlaceholderDiagramEditor(), {
      webviewOptions: { retainContextWhenHidden: false },
    }),
    vscode.commands.registerCommand("csd.createCsd", notImplemented("Create .csd")),
    vscode.commands.registerCommand("csd.addToDiagram", notImplemented("Add to Diagram")),
    vscode.commands.registerCommand("csd.updateFromCode", notImplemented("Update from Code")),
    vscode.commands.registerCommand("csd.openAsCode", notImplemented("Open as Code")),
    vscode.commands.registerCommand("csd.exportSvg", notImplemented("Export as SVG")),
  );
}

export function deactivate(): void {
  // Nothing to clean up yet; module 08 stops the engine process here.
}

class PlaceholderDiagramEditor implements vscode.CustomTextEditorProvider {
  resolveCustomTextEditor(document: vscode.TextDocument, panel: vscode.WebviewPanel): void {
    panel.webview.html = `<!doctype html><html><body>
      <p>CSD diagram editor (protocol ${ProtocolVersion.current}) is not implemented yet.</p>
      <p>${escapeHtml(document.uri.fsPath)}</p>
    </body></html>`;
  }
}

function escapeHtml(text: string): string {
  return text.replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);
}
