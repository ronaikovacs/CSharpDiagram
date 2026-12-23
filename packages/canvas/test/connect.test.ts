import { describe, expect, it } from "vitest";
import { associationEdit, baseTypeEdit, boxAt, connectOptions, defaultMemberName, typeReference } from "../src/connect";
import { GestureController } from "../src/gestures";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const box = (name: string) => model.boxes.find((b) => b.id === NS + name)!;

describe("connect", () => {
  it("offers the association kinds and the valid inheritance (D-150, D-152)", () => {
    expect(connectOptions(model, box("Application"), box("IButton"))).toEqual(["association", "aggregation", "composition", "realization"]);
    expect(connectOptions(model, box("Application"), box("ApplicationConfigurator"))).toEqual(["association", "aggregation", "composition", "generalization"]);
    expect(connectOptions(model, box("IButton"), box("ICheckbox"))).toEqual(["association", "aggregation", "composition", "generalization"]);
    // Already implemented, and an interface cannot derive from a class.
    expect(connectOptions(model, box("WinFactory"), box("IGuiFactory"))).toEqual(["association", "aggregation", "composition"]);
    expect(connectOptions(model, box("IButton"), box("Application"))).toEqual(["association", "aggregation", "composition"]);
  });

  it("allows only association kinds on a self-line", () => {
    expect(connectOptions(model, box("Application"), box("Application"))).toEqual(["association", "aggregation", "composition"]);
  });

  it("names the member after the target, made unique (D-151)", () => {
    expect(defaultMemberName(model, box("Application"), box("IButton"))).toBe("IButton");
    expect(defaultMemberName(model, box("Application"), box("Application"))).toBe("Application2");
    expect(defaultMemberName(model, box("WinFactory"), box("WinButton"))).toBe("WinButton");
  });

  it("sends one addMember with the edge kind, or addBaseType", () => {
    expect(associationEdit(box("Application"), box("IButton"), "composition", " Buttons ", "many")).toEqual({
      kind: "addMember",
      box: NS + "Application",
      member: { kind: "property", name: "Buttons", access: "public", type: "IButton", multiplicity: "many", accessors: "getSet" },
      edgeKind: "composition",
    });
    expect(baseTypeEdit(box("AppConfig"), box("IButton"))).toEqual({ kind: "addBaseType", box: NS + "AppConfig", base: NS + "IButton" });
  });

  it("finds the box under a point", () => {
    const b = box("IButton").bounds;
    expect(boxAt(model, { x: b.x + 2, y: b.y + 2 })?.id).toBe(NS + "IButton");
    expect(boxAt(model, { x: -500, y: -500 })).toBeUndefined();
  });
});

describe("connect review fixes", () => {
  it("does not offer inheritance that would make a cycle", () => {
    expect(connectOptions(model, box("IGuiFactory"), box("WinFactory"))).not.toContain("generalization");
    expect(connectOptions(model, box("IGuiFactory"), box("WinFactory"))).not.toContain("realization");
  });

  it("qualifies a type from another namespace", () => {
    const other = { ...box("IButton"), id: "Other.Ui.Widget`1", header: { ...box("IButton").header, name: "Widget<T>" } };
    expect(typeReference(box("Application"), other)).toBe("Other.Ui.Widget<T>");
    expect(typeReference(box("Application"), box("IButton"))).toBe("IButton");

    // With a template box the header has no type parameters.
    const generic = { ...box("IButton"), id: `${NS}Map\`2`, header: { ...box("IButton").header, name: "+ Map" }, typeParameters: [{ name: "K", constraints: "notnull" }, { name: "V" }], template: { lines: [], bounds: { x: 0, y: 0, width: 1, height: 1 } } };
    expect(typeReference(box("Application"), generic)).toBe("Map<K, V>");
    expect(defaultMemberName(model, box("Application"), generic)).toBe("Map");
  });

  it("offers no association to a static class", () => {
    const util = { ...box("Application"), shape: "staticClass" as const };
    expect(connectOptions(model, box("Application"), util)).toEqual([]);
  });
});

describe("connector gesture", () => {
  const from = box("Application");
  const to = box("IButton").bounds;
  const start = { x: from.bounds.x + from.bounds.width, y: from.bounds.y + 10 };

  it("draws a line and drops on a box", () => {
    const g = new GestureController(model);
    g.down({ id: from.id, part: "connect" }, start);
    const feedback = g.move({ x: to.x + 5, y: to.y + 5 });
    expect(feedback?.link).toEqual({ from: start, to: { x: to.x + 5, y: to.y + 5 }, over: NS + "IButton" });
    expect(g.up({ x: to.x + 5, y: to.y + 5 })).toEqual({ kind: "connect", source: from.id, target: NS + "IButton" });
  });

  it("does nothing on empty canvas or without a drag", () => {
    const g = new GestureController(model);
    g.down({ id: from.id, part: "connect" }, start);
    g.move({ x: -400, y: -400 });
    expect(g.up({ x: -400, y: -400 })).toEqual({ kind: "none" });
    g.down({ id: from.id, part: "connect" }, start);
    expect(g.up(start)).toEqual({ kind: "none" });
  });

  it("still moves the box when dragged elsewhere", () => {
    const g = new GestureController(model);
    g.down({ id: from.id, part: "header" }, { x: from.bounds.x + 5, y: from.bounds.y + 5 });
    expect(g.up({ x: from.bounds.x + 25, y: from.bounds.y + 5 }).kind).toBe("edit");
  });
});
