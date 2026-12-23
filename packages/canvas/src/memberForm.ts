// Member popup (T-0077, D-101, D-102): double-click a member edge's role name or multiplicity → name and multiplicity.
import type { CanvasEdit, Edge, Multiplicity } from "@csd/contract";

export const MULTIPLICITIES: readonly { value: Multiplicity; label: string }[] = [
  { value: "one", label: "1" },
  { value: "zeroOrOne", label: "0..1" },
  { value: "many", label: "*" },
];

/** A key may have no value, so a qualified association is never `1` (T-0161). */
export function canChoose(edge: Edge, multiplicity: Multiplicity): boolean {
  return edge.canSetMultiplicity === true && (edge.qualifier === undefined || multiplicity !== "one");
}

export interface MemberForm {
  name: string;
  /** Undefined when the shown multiplicity is none of the three (e.g. an explicit `1..*`). */
  multiplicity: Multiplicity | undefined;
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
  return { name: member.slice(member.indexOf("::") + 2), multiplicity };
}

/** Changed values as one batch: the multiplicity first, then the rename (ids resolve against the text left by the edit before). */
export function memberEdit(edge: Edge, form: MemberForm): CanvasEdit | undefined {
  const member = edge.member;
  if (member === undefined) {
    return undefined;
  }

  const current = memberFormOf(edge);
  const edits: CanvasEdit[] = [];
  if (form.multiplicity !== undefined && canChoose(edge, form.multiplicity) && form.multiplicity !== current.multiplicity) {
    edits.push({ kind: "setMultiplicity", member, multiplicity: form.multiplicity });
  }

  const name = form.name.trim();
  if (name !== "" && name !== current.name) {
    edits.push({ kind: "renameMember", member, name });
  }

  return edits.length === 0 ? undefined : edits.length === 1 ? edits[0] : { kind: "batch", edits };
}
