// Shared bits of the command adapters (conversion, export).
import * as vscode from "vscode";
import { EngineUnavailableError } from "./engineClient";

/** Logs a failed command and shows it, except where the engine already showed its own message. */
export function failureHandler(what: string, log: (line: string) => void): (error: unknown) => void {
  return (error) => {
    const message = error instanceof Error ? error.message : String(error);
    log(`${what} failed: ${message}`);
    // The restart limit has its own message with Restart Engine (D-55); the runtime lookup shows its own too.
    if (!(error instanceof EngineUnavailableError && error.reason !== "stopped")) {
      void vscode.window.showErrorMessage(`CSD: ${what} failed: ${message}`);
    }
  };
}

/** The `.csd` open in the active text editor, if any. */
export function activeCsdText(): vscode.Uri | undefined {
  const uri = vscode.window.activeTextEditor?.document.uri;
  return uri !== undefined && uri.path.toLowerCase().endsWith(".csd") ? uri : undefined;
}

/** The argument if it is a Uri: menus pass other objects too (the title bar passes the editor's group and index). */
export function asUri(value: unknown): vscode.Uri | undefined {
  return value instanceof vscode.Uri ? value : undefined;
}
