// Type parameters popup (T-0165): the rows for a box and the one edit they give.
import type { Box, CanvasEdit, TypeParameterChange } from "@csd/contract";

export interface TypeParameterRow {
  /** The current name of an existing type parameter; undefined for a new one. */
  from: string | undefined;
  name: string;
  constraints: string;
}

/** What the constraints field suggests. */
export const CONSTRAINTS: readonly string[] = ["class", "struct", "notnull", "unmanaged", "new()", "class, new()"];

/** Every kind of type but enums can be generic. */
export function canBeGeneric(box: Box): boolean {
  return box.kind !== "enum";
}

export function typeParameterRows(box: Box): TypeParameterRow[] {
  return (box.typeParameters ?? []).map((p) => ({ from: p.name, name: p.name, constraints: p.constraints ?? "" }));
}

/** `T` for the first one, then `T2`, `T3`… */
export function nextTypeParameterName(rows: readonly TypeParameterRow[]): string {
  const taken = new Set(rows.map((r) => r.name.trim()));
  for (let i = 1; ; i++) {
    const name = i === 1 ? "T" : `T${i}`;
    if (!taken.has(name)) {
      return name;
    }
  }
}

const IDENTIFIER = /^[\p{L}_][\p{L}\p{N}_]*$/u;

/** What the popup can say itself; the engine checks the rest (uses inside the type, names with another meaning, constraints). */
export function typeParameterProblem(rows: readonly TypeParameterRow[]): string | undefined {
  const seen = new Set<string>();
  for (const row of rows) {
    const name = row.name.trim();
    if (name === "") {
      return row.from === undefined ? "Every type parameter needs a name." : `Enter a name for '${row.from}', or remove it.`;
    }

    if (!IDENTIFIER.test(name)) {
      return `'${name}' is not a valid name.`;
    }

    if (seen.has(name)) {
      return `Two type parameters are called '${name}'.`;
    }

    seen.add(name);
  }

  return undefined;
}

/** All type parameters as one edit; undefined when nothing changed. */
export function typeParametersEdit(box: Box, rows: readonly TypeParameterRow[]): CanvasEdit | undefined {
  const parameters = rows.map((r): TypeParameterChange => ({
    name: r.name.trim(),
    ...(r.from === undefined ? {} : { from: r.from }),
    ...(r.constraints.trim() === "" ? {} : { constraints: r.constraints.trim() }),
  }));
  const current = typeParameterRows(box);
  const same = parameters.length === current.length && parameters.every((p, i) => p.from === current[i]!.from && p.name === current[i]!.name && (p.constraints ?? "") === current[i]!.constraints);
  return same ? undefined : { kind: "setTypeParameters", box: box.id, parameters };
}
