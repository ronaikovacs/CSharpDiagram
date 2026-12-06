import type { DiagramModel } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { elementAt } from "../src/reveal";
import { readEditSettings } from "../src/settings";
import { goldenModel } from "./engine";

function read(values: Record<string, unknown>, changed: string[] = []) {
  return readEditSettings((k) => values[k], (k) => changed.includes(k));
}

describe("readEditSettings", () => {
  it("defaults", () => {
    expect(read({})).toEqual({ typeLevelEdgeForm: "generic", jogThreshold: 4, minStub: 10 });
  });

  it("maps the csd.* values", () => {
    expect(read({ typeLevelEdgeForm: "string", "routes.jogThreshold": 6, "routes.minStub": 12 }, ["routes.jogThreshold"])).toEqual({
      typeLevelEdgeForm: "string",
      jogThreshold: 6,
      minStub: 12,
    });
  });

  it("a grid sets the jog threshold unless the user changed it", () => {
    expect(read({ grid: 20, "routes.jogThreshold": 4 })).toEqual({ typeLevelEdgeForm: "generic", jogThreshold: 20, minStub: 10, grid: 20 });
    expect(read({ grid: 20, "routes.jogThreshold": 5 }, ["routes.jogThreshold"])).toMatchObject({ jogThreshold: 5, grid: 20 });
    expect(read({ grid: 0 })).not.toHaveProperty("grid");
  });

  it("ignores values of the wrong type", () => {
    expect(read({ "routes.minStub": "12", "routes.jogThreshold": -1 }, ["routes.jogThreshold"])).toMatchObject({ minStub: 10, jogThreshold: 4 });
  });
});

describe("elementAt", () => {
  const model = (goldenModel as { model: DiagramModel }).model;
  const box = model.boxes.find((b) => b.compartments.some((c) => c.lines.length > 0))!;
  const line = box.compartments.flatMap((c) => c.lines)[0]!;

  it("a member line wins over its box", () => {
    expect(elementAt(model, line.source.start)).toBe(line.id);
  });

  it("the box outside its member lines", () => {
    expect(elementAt(model, box.source.start)).toBe(box.id);
  });

  it("outside every type → undefined", () => {
    expect(elementAt(model, { line: 0, character: 0 })).toBeUndefined();
  });
});
