import { describe, expect, it } from "vitest";
import fixture from "../../../tests/fixtures/AbstractFactory.model.json";
import type { Box, EdgeKind, RenderResult, TypeKind } from "../src/index";

// JSON imports widen string literals to `string`, so the fixture is checked against RenderResult with its
// string-literal unions widened. This catches missing, extra-typed and misnamed properties at compile time;
// the literal values themselves are checked by the C# round trip (DiagramModelTests.FixtureRoundTrips).
type Widen<T> = T extends string
  ? string
  : T extends number
    ? number
    : T extends boolean
      ? boolean
      : T extends readonly (infer U)[]
        ? Widen<U>[]
        : T extends object
          ? { [K in keyof T]: Widen<T[K]> }
          : T;

const checked: Widen<RenderResult> = fixture;
const result = checked as RenderResult;

const typeKinds: readonly TypeKind[] = ["class", "interface", "struct", "record", "recordStruct", "enum", "delegate"];
const edgeKinds: readonly EdgeKind[] = [
  "generalization",
  "realization",
  "association",
  "aggregation",
  "composition",
  "dependency",
  "nesting",
];

describe("AbstractFactory fixture", () => {
  it("has the elements of the mock-up", () => {
    expect(result.model?.boxes).toHaveLength(12);
    expect(result.model?.notes).toHaveLength(3);
    expect(result.diagnostics).toEqual([]);
  });

  it("uses only kinds the contract defines", () => {
    const boxes: Box[] = result.model?.boxes ?? [];
    for (const box of boxes) {
      expect(typeKinds).toContain(box.kind);
    }
    for (const edge of result.model?.edges ?? []) {
      expect(edgeKinds).toContain(edge.kind);
    }
  });
});
