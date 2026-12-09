import type { Edge } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { memberEdit, memberFormOf } from "../src/memberForm";

const label = (role: "roleName" | "multiplicity", text: string) => ({ role, text, position: { x: 0, y: 0 }, anchor: "start" as const, underline: false, moved: false });
const edge = {
  id: "association:S.A::_peer",
  kind: "association",
  source: "S.A",
  target: "S.B",
  points: [],
  routed: 0,
  from: { side: "right", position: 0.5, fixed: false },
  to: { side: "left", position: 0.5, fixed: false },
  labels: [label("roleName", "peer"), label("multiplicity", "0..1")],
  member: "S.A::_peer",
  access: "private",
  canSetMultiplicity: true,
} satisfies Edge;

describe("member popup (T-0077)", () => {
  it("shows the member's name, not the label text, and the shown multiplicity", () => {
    expect(memberFormOf(edge)).toEqual({ name: "_peer", multiplicity: "zeroOrOne" });
    expect(memberFormOf({ ...edge, labels: [label("multiplicity", "1..*")] }).multiplicity).toBeUndefined();
  });

  it("sends nothing when nothing changed", () => {
    expect(memberEdit(edge, { name: " _peer ", multiplicity: "zeroOrOne" })).toBeUndefined();
  });

  it("sends one edit, or a batch with the multiplicity before the rename", () => {
    expect(memberEdit(edge, { name: "_peer", multiplicity: "many" })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
    expect(memberEdit(edge, { name: "_other", multiplicity: "one" })).toEqual({
      kind: "batch",
      edits: [
        { kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "one" },
        { kind: "renameMember", member: "S.A::_peer", name: "_other" },
      ],
    });
  });

  it("never sends a multiplicity where it cannot be set (qualified associations)", () => {
    expect(memberEdit({ ...edge, canSetMultiplicity: false }, { name: "_peer", multiplicity: "many" })).toBeUndefined();
  });
});
