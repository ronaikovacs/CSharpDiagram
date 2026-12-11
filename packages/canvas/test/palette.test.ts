import type { DiagramModel } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { OTHER_KINDS, PALETTE, addTypeEdit, defaultTypeName, typeNameProblem } from "../src/palette";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const empty: DiagramModel = { ...model, boxes: [], edges: [], notes: [], hidden: [] };

describe("palette (D-179)", () => {
  it("offers class, interface and enum (D-182)", () => {
    expect(PALETTE.map((k) => [k.shape, k.label])).toEqual([
      ["class", "Class"],
      ["interface", "Interface"],
      ["enum", "Enum"],
    ]);
  });

  it("+ Other lists every other kind addType accepts", () => {
    expect(OTHER_KINDS.map((k) => k.shape)).toEqual(["abstractClass", "staticClass", "struct", "record", "recordStruct"]);
  });

  it("the default name is the kind's stem with the first free number", () => {
    expect(defaultTypeName(empty, "class")).toBe("Class1");
    expect(defaultTypeName(empty, "interface")).toBe("Interface1");
    expect(defaultTypeName(empty, "enum")).toBe("Enum1");
    expect(defaultTypeName(empty, "recordStruct")).toBe("RecordStruct1");
  });

  it("skips names of shown and hidden types, also generic and nested ones", () => {
    const box = model.boxes[0]!;
    const taken: DiagramModel = {
      ...empty,
      boxes: [
        { ...box, id: `${NS}Class1` },
        { ...box, id: `${NS}Class2\`1` },
        { ...box, id: `${NS}Outer.Class3` },
      ],
      hidden: [
        { id: `${NS}Class4`, name: "Class4" },
        { id: `${NS}Other::Class5`, name: "Class5" },
      ],
    };
    // A hidden member named Class5 is not a type.
    expect(defaultTypeName(taken, "class")).toBe("Class5");
    expect(defaultTypeName(taken, "enum")).toBe("Enum1");
  });

  it("refuses an empty or non-identifier name before sending; keywords are the engine's call", () => {
    expect(typeNameProblem("  ")).toBe("Enter a name.");
    expect(typeNameProblem("1Order")).toBe("'1Order' is not a valid name.");
    expect(typeNameProblem("Order Line")).toBe("'Order Line' is not a valid name.");
    expect(typeNameProblem(" Order ")).toBeUndefined();
    expect(typeNameProblem("class")).toBeUndefined();
    expect(typeNameProblem("Ügyfél")).toBeUndefined();
    expect(typeNameProblem("Order-Line")).toBe("'Order-Line' is not a valid name.");
  });

  it("sends addType with the trimmed name at the rounded diagram point", () => {
    expect(addTypeEdit("abstractClass", " Shape ", { x: 40.4, y: 99.6 })).toEqual({ kind: "addType", shape: "abstractClass", name: "Shape", x: 40, y: 100 });
  });
});
