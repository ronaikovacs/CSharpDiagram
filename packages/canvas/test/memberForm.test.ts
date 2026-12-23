import type { Edge } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { canChoose, memberEdit, memberFormOf } from "../src/memberForm";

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

  it("without a multiplicity label, the spec's multiplicity is the current one (D-186: a derived 1 is not drawn)", () => {
    const spec = { kind: "field" as const, name: "_peer", access: "private" as const, type: "B", multiplicity: "one" as const };
    const noLabel = { ...edge, labels: [label("roleName", "- _peer")], spec };
    expect(memberFormOf(noLabel).multiplicity).toBe("one");
    expect(memberEdit(noLabel, { name: "_peer", multiplicity: "one" })).toBeUndefined();
    expect(memberEdit(noLabel, { name: "_peer", multiplicity: "many" })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
  });

  it("the spec wins over a label written as an override", () => {
    // `[Association("1")] public B? _peer`: the type says 0..1, so picking 1 writes it.
    const spec = { kind: "field" as const, name: "_peer", access: "private" as const, type: "B?", multiplicity: "zeroOrOne" as const };
    const overridden = { ...edge, labels: [label("multiplicity", "1")], spec };
    expect(memberFormOf(overridden).multiplicity).toBe("zeroOrOne");
    expect(memberEdit(overridden, { name: "_peer", multiplicity: "one" })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "one" });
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

  it("offers 0..1 and * for a qualified association, never 1 (T-0161)", () => {
    // The spec of a dictionary has no multiplicity: the label has it.
    const spec = { kind: "field" as const, name: "_peer", access: "private" as const, type: "Dictionary<string, B>" };
    const qualified = { ...edge, spec, qualifier: { lines: ["key : string"], bounds: { x: 0, y: 0, width: 1, height: 1 } } };
    expect(memberFormOf(qualified).multiplicity).toBe("zeroOrOne");
    expect((["one", "zeroOrOne", "many"] as const).map((m) => canChoose(qualified, m))).toEqual([false, true, true]);
    expect((["one", "zeroOrOne", "many"] as const).map((m) => canChoose(edge, m))).toEqual([true, true, true]);
    expect(memberEdit(qualified, { name: "_peer", multiplicity: "one" })).toBeUndefined();
    expect(memberEdit(qualified, { name: "_peer", multiplicity: "many" })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
  });

  it("never sends a multiplicity where it cannot be set", () => {
    expect(memberEdit({ ...edge, canSetMultiplicity: false }, { name: "_peer", multiplicity: "many" })).toBeUndefined();
  });
});
