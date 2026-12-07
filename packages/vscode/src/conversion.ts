// Conversion commands without `vscode` (D-53): which diagram gets new types (D-73), the suggested file name of a new
// `.csd`, the source file limit (D-70) and how engine diagnostics become messages.
import type { Diagnostic } from "@csd/contract";

/** At most this many `.cs` files are sent to the engine (D-70). */
export const MAX_SOURCE_FILES = 5000;

/** Folders never searched for `.cs` files (D-70). `files.exclude` does not apply (findFiles ignores it when given an exclude). */
export const SKIPPED_FOLDERS = ["bin", "obj", "node_modules", ".git"];

/** The glob of the skipped folders, for `workspace.findFiles`. */
export const SKIPPED_GLOB = `**/{${SKIPPED_FOLDERS.join(",")}}/**`;

export type Target<T> = { kind: "use"; uri: T } | { kind: "pick"; uris: T[] } | { kind: "none" };

/** *Add to Diagram* target (D-73): the active diagram, else the only open `.csd`, else a choice among the open ones. */
export function chooseTarget<T>(active: T | undefined, open: readonly T[]): Target<T> {
  if (active !== undefined) {
    return { kind: "use", uri: active };
  }

  if (open.length === 1) {
    return { kind: "use", uri: open[0]! };
  }

  return open.length === 0 ? { kind: "none" } : { kind: "pick", uris: [...open] };
}

/** The suggested name of a new `.csd`: `Orders.cs` → `Orders.csd`, folder `Orders` → `Orders.csd`. */
export function suggestedName(name: string, isFolder: boolean): string {
  const base = isFolder ? name : name.replace(/\.cs$/i, "");
  return `${base.length > 0 ? base : "Diagram"}.csd`;
}

/** Keeps the first `limit` files; `truncated` says whether some were left out. */
export function limitFiles<T>(files: readonly T[], limit = MAX_SOURCE_FILES): { files: T[]; truncated: boolean } {
  return { files: files.slice(0, limit), truncated: files.length > limit };
}

export interface Messages {
  warnings: string[];
  infos: string[];
}

/** Engine diagnostics as messages: warnings (problems in the sources) and notes ("nothing to add"). */
export function messagesOf(diagnostics: readonly Diagnostic[]): Messages {
  return {
    warnings: diagnostics.filter((d) => d.severity !== "info").map((d) => d.message),
    infos: diagnostics.filter((d) => d.severity === "info").map((d) => d.message),
  };
}
