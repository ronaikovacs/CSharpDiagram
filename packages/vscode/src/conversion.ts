// Conversion commands without `vscode` (D-53): which diagram gets new types (D-73), the suggested file name of a new
// `.csd`, the source file limit (D-70) and how engine diagnostics become messages.
import type { Diagnostic, SourceFile } from "@csd/contract";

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

/** One declaration of a referenced type found in a source file (T-0112). */
export interface Declaration {
  name: string;
  path: string;
}

/**
 * T-0112: where the sources declare the named types (class, interface, struct, record, enum or delegate), in the order of
 * `names`, then of the sources. A text search, so a declaration inside a comment counts too; the engine adds only real ones.
 */
export function declarationsOf(names: readonly string[], sources: readonly SourceFile[]): Declaration[] {
  const found: Declaration[] = [];
  for (const name of names) {
    if (!/^[A-Za-z_][A-Za-z0-9_]*$/.test(name)) {
      continue;
    }

    const pattern = new RegExp(`\\b(?:(?:class|interface|struct|enum|record)\\s+(?:class\\s+|struct\\s+)?${name}\\b|delegate\\s+[^;(){}\\n]*?\\b${name}\\s*[<(])`);
    for (const source of sources) {
      if (pattern.test(source.text)) {
        found.push({ name, path: source.path });
      }
    }
  }

  return found;
}

/** T-0117: the question before overwriting files (D-201). */
export function overwriteQuestion(existing: number, total: number): string {
  const what = existing === 1 ? "1 file already exists" : `${existing} files already exist`;
  return `${what} (of ${total} to generate). Overwrite ${existing === 1 ? "it" : "them"}?`;
}

/** T-0117: a relative `/`-separated path that stays inside the folder it is joined to (no `..`, no root, no drive). */
export function safePath(path: string): boolean {
  const parts = path.split("/");
  return path.length > 0 && !path.includes("\\") && !/^[A-Za-z]:/.test(path) && parts.every((p) => p.length > 0 && p !== "." && p !== "..");
}
