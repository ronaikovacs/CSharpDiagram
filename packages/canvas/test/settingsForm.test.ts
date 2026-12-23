import type { DiagramModel } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { formOf, patterns, settingsEdit } from "../src/settingsForm";

const model = {
  bounds: { x: 0, y: 0, width: 0, height: 0 },
  boxes: [],
  edges: [],
  notes: [],
  hidden: [],
  title: "Shop",
  settings: { memberStyle: "uml", templateBoxes: false, dependencies: ["returnType"], scopedDependencies: false, include: ["Shop.*"], exclude: [] },
} satisfies DiagramModel;

describe("Diagram Settings form (T-0071)", () => {
  it("is filled from the model", () => {
    expect(formOf(model)).toEqual({ title: "Shop", memberStyle: "uml", templateBoxes: false, dependencies: ["returnType"], include: "Shop.*", exclude: "" });
  });

  it("sends nothing when nothing changed", () => {
    expect(settingsEdit(model, { ...formOf(model), include: "  Shop.*  \n\n" })).toBeUndefined();
    expect(settingsEdit(model, { ...formOf(model), title: " Shop " })).toBeUndefined();
  });

  it("sends only the changed settings as one batch", () => {
    const edit = settingsEdit(model, { ...formOf(model), memberStyle: "cSharp", dependencies: ["eventType", "parameter", "returnType"] });
    expect(edit).toEqual({
      kind: "batch",
      edits: [
        { kind: "setMemberStyle", style: "cSharp" },
        { kind: "setDependencies", sources: ["parameter", "returnType", "eventType"] },
      ],
    });
  });

  it("switches template boxes", () => {
    expect(settingsEdit(model, { ...formOf(model), templateBoxes: true })).toEqual({ kind: "batch", edits: [{ kind: "setTemplateBoxes", shown: true }] });
  });

  it("an empty title removes it; scope sends both lists", () => {
    const edit = settingsEdit(model, { ...formOf(model), title: "", exclude: "Shop.Internal.*" });
    expect(edit).toEqual({
      kind: "batch",
      edits: [
        { kind: "setTitle" },
        { kind: "setScope", include: ["Shop.*"], exclude: ["Shop.Internal.*"] },
      ],
    });
  });

  it("dependency order does not count as a change", () => {
    const two = { ...model, settings: { ...model.settings, dependencies: ["returnType", "parameter"] } } satisfies DiagramModel;
    expect(settingsEdit(two, { ...formOf(two), dependencies: ["parameter", "returnType"] })).toBeUndefined();
  });

  it("splits patterns by line", () => {
    expect(patterns("A.*\r\n  B.X \n\n")).toEqual(["A.*", "B.X"]);
  });
});
