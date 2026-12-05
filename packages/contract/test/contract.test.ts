import { describe, expect, it } from "vitest";
import { FormatVersion, ProtocolVersion, type Range, type Side, type TextEdit } from "../src/index";

describe("@csd/contract", () => {
  it("exports the versions as constants", () => {
    expect(ProtocolVersion.current).toBe("0.1");
    expect(FormatVersion.supported).toContain(FormatVersion.current);
  });

  it("types JSON written by the engine", () => {
    // Same JSON as ContractJsonTests.TextEditRoundTripsWithRangeAndPositions on the C# side.
    const edit: TextEdit = JSON.parse(
      '{"range":{"start":{"line":3,"character":4},"end":{"line":3,"character":9}},"newText":"Size(10, 20)"}',
    );
    const range: Range = edit.range;
    const side: Side = "top";
    expect(range.end.character - range.start.character).toBe(5);
    expect(side).toBe("top");
  });
});
