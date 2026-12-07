import type { Diagnostic } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { chooseTarget, limitFiles, messagesOf, SKIPPED_GLOB, suggestedName } from "../src/conversion";

describe("conversion commands (T-0053)", () => {
  it("adds to the active diagram, else the only open one, else asks (D-73)", () => {
    expect(chooseTarget("a.csd", ["b.csd", "c.csd"])).toEqual({ kind: "use", uri: "a.csd" });
    expect(chooseTarget(undefined, ["b.csd"])).toEqual({ kind: "use", uri: "b.csd" });
    expect(chooseTarget(undefined, ["b.csd", "c.csd"])).toEqual({ kind: "pick", uris: ["b.csd", "c.csd"] });
    expect(chooseTarget(undefined, [])).toEqual({ kind: "none" });
  });

  it("suggests the item's name", () => {
    expect(suggestedName("Orders.cs", false)).toBe("Orders.csd");
    expect(suggestedName("Orders.CS", false)).toBe("Orders.csd");
    expect(suggestedName("Orders", true)).toBe("Orders.csd");
    expect(suggestedName(".cs", false)).toBe("Diagram.csd");
  });

  it("limits the number of source files (D-70)", () => {
    expect(limitFiles([1, 2, 3], 2)).toEqual({ files: [1, 2], truncated: true });
    expect(limitFiles([1, 2], 2)).toEqual({ files: [1, 2], truncated: false });
    expect(SKIPPED_GLOB).toBe("**/{bin,obj,node_modules,.git}/**");
  });

  it("turns diagnostics into warnings and notes", () => {
    const range = { start: { line: 0, character: 0 }, end: { line: 0, character: 0 } };
    const d = (severity: Diagnostic["severity"], message: string): Diagnostic => ({ range, severity, code: "CSD0200", message });
    expect(messagesOf([d("warning", "w"), d("info", "i"), d("error", "e")])).toEqual({ warnings: ["w", "e"], infos: ["i"] });
  });
});
