import type { Edge } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { canChoose, memberEdit, memberFormOf, memberFormProblem } from "../src/memberForm";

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
    expect(memberFormOf(edge)).toEqual({ name: "_peer", multiplicity: "zeroOrOne", qualifiers: [] });
    expect(memberFormOf({ ...edge, labels: [label("multiplicity", "1..*")] }).multiplicity).toBeUndefined();
  });

  it("without a multiplicity label, the spec's multiplicity is the current one (D-186: a derived 1 is not drawn)", () => {
    const spec = { kind: "field" as const, name: "_peer", access: "private" as const, type: "B", multiplicity: "one" as const };
    const noLabel = { ...edge, labels: [label("roleName", "- _peer")], spec };
    expect(memberFormOf(noLabel).multiplicity).toBe("one");
    expect(memberEdit(noLabel, { name: "_peer", multiplicity: "one", qualifiers: [] })).toBeUndefined();
    expect(memberEdit(noLabel, { name: "_peer", multiplicity: "many", qualifiers: [] })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
  });

  it("the spec wins over a label written as an override", () => {
    // `[Association("1")] public B? _peer`: the type says 0..1, so picking 1 writes it.
    const spec = { kind: "field" as const, name: "_peer", access: "private" as const, type: "B?", multiplicity: "zeroOrOne" as const };
    const overridden = { ...edge, labels: [label("multiplicity", "1")], spec };
    expect(memberFormOf(overridden).multiplicity).toBe("zeroOrOne");
    expect(memberEdit(overridden, { name: "_peer", multiplicity: "one", qualifiers: [] })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "one" });
  });

  it("sends nothing when nothing changed", () => {
    expect(memberEdit(edge, { name: " _peer ", multiplicity: "zeroOrOne", qualifiers: [] })).toBeUndefined();
  });

  it("sends one edit, or a batch with the multiplicity before the rename", () => {
    expect(memberEdit(edge, { name: "_peer", multiplicity: "many", qualifiers: [] })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
    expect(memberEdit(edge, { name: "_other", multiplicity: "one", qualifiers: [] })).toEqual({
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
    const qualified = { ...edge, spec, qualifier: { lines: ["key : string"], bounds: { x: 0, y: 0, width: 1, height: 1 }, parts: [{ type: "string" }] } };
    expect(memberFormOf(qualified).multiplicity).toBe("zeroOrOne");
    expect((["one", "zeroOrOne", "many"] as const).map((m) => canChoose(qualified, m))).toEqual([false, true, true]);
    expect((["one", "zeroOrOne", "many"] as const).map((m) => canChoose(edge, m))).toEqual([true, true, true]);
    expect(memberEdit(qualified, { name: "_peer", multiplicity: "one", qualifiers: [{ name: "", type: "string" }] })).toBeUndefined();
    expect(memberEdit(qualified, { name: "_peer", multiplicity: "many", qualifiers: [{ name: "", type: "string" }] })).toEqual({ kind: "setMultiplicity", member: "S.A::_peer", multiplicity: "many" });
  });

  it("never sends a multiplicity where it cannot be set", () => {
    expect(memberEdit({ ...edge, canSetMultiplicity: false }, { name: "_peer", multiplicity: "many", qualifiers: [] })).toBeUndefined();
  });

  describe("qualifiers (T-0162)", () => {
    const member = "S.A::_peer";
    const qualified: Edge = { ...edge, qualifier: { lines: ["sku : string"], bounds: { x: 0, y: 0, width: 1, height: 1 }, parts: [{ type: "string", name: "sku" }] } };
    const many: Edge = { ...edge, labels: [label("multiplicity", "*")] };

    it("adds, changes and removes them; the multiplicity is sent only when it differs from what they give", () => {
      expect(memberEdit(many, { name: "_peer", multiplicity: "zeroOrOne", qualifiers: [{ name: " sku ", type: " string " }] }))
        .toEqual({ kind: "setQualifier", member, qualifiers: [{ type: "string", name: "sku" }] });
      expect(memberEdit(many, { name: "_bySku", multiplicity: "many", qualifiers: [{ name: "a", type: "string" }, { name: "", type: "int" }] })).toEqual({
        kind: "batch",
        edits: [
          { kind: "setQualifier", member, qualifiers: [{ type: "string", name: "a" }, { type: "int" }] },
          { kind: "setMultiplicity", member, multiplicity: "many" },
          { kind: "renameMember", member, name: "_bySku" },
        ],
      });
      expect(memberFormOf(qualified).qualifiers).toEqual([{ name: "sku", type: "string" }]);
      expect(memberEdit(qualified, { ...memberFormOf(qualified) })).toBeUndefined();
      expect(memberEdit(qualified, { name: "_peer", multiplicity: "many", qualifiers: [] })).toEqual({ kind: "setQualifier", member, qualifiers: [] });
      expect(memberEdit(qualified, { name: "_peer", multiplicity: "one", qualifiers: [] })).toEqual({
        kind: "batch",
        edits: [{ kind: "setQualifier", member, qualifiers: [] }, { kind: "setMultiplicity", member, multiplicity: "one" }],
      });
    });

    it("says what is missing or wrong", () => {
      const problem = (...qualifiers: { name: string; type: string }[]) => memberFormProblem({ name: "_peer", multiplicity: "zeroOrOne", qualifiers });
      expect(problem()).toBeUndefined();
      expect(problem({ name: "", type: "int" }, { name: "", type: "int" }, { name: "név", type: "int" })).toBeUndefined();
      expect(problem({ name: "", type: " " })).toBe("Every qualifier needs a type.");
      expect(problem({ name: "sku", type: "" })).toBe("Enter a type for 'sku'.");
      expect(problem({ name: "1a", type: "int" })).toBe("'1a' is not a valid name.");
      expect(problem({ name: "a", type: "int" }, { name: "a ", type: "int" })).toBe("Two qualifiers are called 'a'.");
    });
  });
});
