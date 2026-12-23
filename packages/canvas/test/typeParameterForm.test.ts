import type { Box } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { canBeGeneric, nextTypeParameterName, typeParameterProblem, typeParameterRows, typeParametersEdit } from "../src/typeParameterForm";
import { abstractFactory } from "./fixture";

const plain = abstractFactory().boxes[0]!;
const box: Box = { ...plain, typeParameters: [{ name: "K", constraints: "notnull" }, { name: "V" }] };

describe("Type Parameters popup (T-0165)", () => {
  it("lists the type parameters and sends nothing when nothing changed", () => {
    expect(typeParameterRows(plain)).toEqual([]);
    expect(typeParameterRows(box)).toEqual([{ from: "K", name: "K", constraints: "notnull" }, { from: "V", name: "V", constraints: "" }]);
    expect(typeParametersEdit(box, typeParameterRows(box))).toBeUndefined();
    expect(typeParametersEdit(plain, [])).toBeUndefined();
  });

  it("sends all type parameters, kept ones with their current name", () => {
    expect(typeParametersEdit(box, [{ from: "V", name: " TValue ", constraints: "" }, { from: undefined, name: "U", constraints: " new() " }])).toEqual({
      kind: "setTypeParameters",
      box: box.id,
      parameters: [{ name: "TValue", from: "V" }, { name: "U", constraints: "new()" }],
    });
    expect(typeParametersEdit(box, [])).toEqual({ kind: "setTypeParameters", box: box.id, parameters: [] });
    // Removed and added again under the same name: a new one.
    expect(typeParametersEdit(box, [typeParameterRows(box)[0]!, { from: undefined, name: "V", constraints: "" }])).toEqual({
      kind: "setTypeParameters",
      box: box.id,
      parameters: [{ name: "K", from: "K", constraints: "notnull" }, { name: "V" }],
    });
  });

  it("suggests a free name", () => {
    expect(nextTypeParameterName([])).toBe("T");
    expect(nextTypeParameterName([{ from: "T", name: "T", constraints: "" }, { from: undefined, name: "T2", constraints: "" }])).toBe("T3");
  });

  it("says what is missing or wrong", () => {
    const problem = (...names: [string | undefined, string][]) => typeParameterProblem(names.map(([from, name]) => ({ from, name, constraints: "" })));
    expect(problem(["T", "T"], [undefined, "Ü"])).toBeUndefined();
    expect(problem([undefined, " "])).toBe("Every type parameter needs a name.");
    expect(problem(["T", ""])).toBe("Enter a name for 'T', or remove it.");
    expect(problem(["T", "1a"])).toBe("'1a' is not a valid name.");
    expect(problem(["T", "A"], [undefined, "A "])).toBe("Two type parameters are called 'A'.");
  });

  it("is not for enums", () => {
    expect([canBeGeneric(plain), canBeGeneric({ ...plain, kind: "delegate" }), canBeGeneric({ ...plain, kind: "enum" })]).toEqual([true, true, false]);
  });
});
