// Member popup (T-0077, T-0162, D-101, D-102): double-click a member edge's role name, multiplicity or qualifier → name, qualifiers and multiplicity.
import type { CanvasEdit, Edge, Multiplicity, QualifierPart } from "@csd/contract";

export const MULTIPLICITIES: readonly { value: Multiplicity; label: string }[] = [
  { value: "one", label: "1" },
  { value: "zeroOrOne", label: "0..1" },
  { value: "many", label: "*" },
];

/** A key may have no value, so a qualified association is never `1` (T-0161). */
export function canChoose(edge: Edge, multiplicity: Multiplicity, qualified = edge.qualifier !== undefined): boolean {
  return edge.canSetMultiplicity === true && (!qualified || multiplicity !== "one");
}

/** The type of a qualifier whose type is left empty. */
export const DEFAULT_QUALIFIER_TYPE = "string";

/** A row of the qualifier list; an empty name shows the default (`key`, `Item1`), an empty type is `string`. */
export interface QualifierRow {
  name: string;
  type: string;
}

export interface MemberForm {
  name: string;
  /** Undefined when the shown multiplicity is none of the three (e.g. an explicit `1..*`). */
  multiplicity: Multiplicity | undefined;
  qualifiers: readonly QualifierRow[];
}

/**
 * The member's name (from its id, D-108: the name is primary) and its current multiplicity: the spec's (diagram-contract 4.2;
 * a derived 1 is not drawn, D-186), or for members without one there (qualified associations) the one the label shows.
 */
export function memberFormOf(edge: Edge): MemberForm {
  const member = edge.member ?? "";
  const text = edge.labels.find((l) => l.role === "multiplicity")?.text;
  const multiplicity =
    edge.spec?.multiplicity !== undefined ? edge.spec.multiplicity
    : text === "1" ? "one" : text === "0..1" ? "zeroOrOne" : text === "*" || text === "0..*" ? "many" : undefined;
  return {
    name: member.slice(member.indexOf("::") + 2),
    multiplicity,
    qualifiers: (edge.qualifier?.parts ?? []).map((p) => ({ name: p.name ?? "", type: p.type })),
  };
}

/** The multiplicity the engine gives when qualifiers are added (one per key) or removed (`List<T>`); otherwise the current one. */
export function multiplicityAfter(edge: Edge, qualified: boolean): Multiplicity | undefined {
  return qualified === (edge.qualifier !== undefined) ? memberFormOf(edge).multiplicity : qualified ? "zeroOrOne" : "many";
}

const IDENTIFIER = /^[\p{L}_][\p{L}\p{N}_]*$/u;

/** What the popup can say itself; the engine checks the rest (C# types, names C# does not allow in a tuple). */
export function memberFormProblem(form: MemberForm): string | undefined {
  const seen = new Set<string>();
  for (const row of form.qualifiers) {
    const name = row.name.trim();
    if (name !== "" && !IDENTIFIER.test(name)) {
      return `'${name}' is not a valid name.`;
    }

    if (name !== "" && seen.has(name)) {
      return `Two qualifiers are called '${name}'.`;
    }

    seen.add(name);
  }

  return undefined;
}

/** Changed values as one batch: the qualifiers, the multiplicity where it differs from what they give, then the rename (ids resolve against the text left by the edit before). */
export function memberEdit(edge: Edge, form: MemberForm): CanvasEdit | undefined {
  const member = edge.member;
  if (member === undefined) {
    return undefined;
  }

  const current = memberFormOf(edge);
  const edits: CanvasEdit[] = [];
  const qualifiers = form.qualifiers.map((q): QualifierPart => ({ type: q.type.trim() || DEFAULT_QUALIFIER_TYPE, ...(q.name.trim() === "" ? {} : { name: q.name.trim() }) }));
  const text = (parts: readonly QualifierPart[]) => JSON.stringify(parts.map((p) => [p.type, p.name ?? ""]));
  if (edge.canSetMultiplicity === true && text(qualifiers) !== text(edge.qualifier?.parts ?? [])) {
    edits.push({ kind: "setQualifier", member, qualifiers });
  }

  const qualified = qualifiers.length > 0;
  if (form.multiplicity !== undefined && canChoose(edge, form.multiplicity, qualified) && form.multiplicity !== multiplicityAfter(edge, qualified)) {
    edits.push({ kind: "setMultiplicity", member, multiplicity: form.multiplicity });
  }

  const name = form.name.trim();
  if (name !== "" && name !== current.name) {
    edits.push({ kind: "renameMember", member, name });
  }

  return edits.length === 0 ? undefined : edits.length === 1 ? edits[0] : { kind: "batch", edits };
}
