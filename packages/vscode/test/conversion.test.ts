import type { Diagnostic } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { chooseTarget, declarationsOf, limitFiles, overwriteQuestion, safePath, messagesOf, SKIPPED_GLOB, suggestedName } from "../src/conversion";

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

describe("declarationsOf (T-0112)", () => {
  const sources = [
    { path: "a.cs", text: "namespace A;\npublic sealed class Order { }\npublic record struct Money(decimal Amount);\n" },
    { path: "b.cs", text: "public interface IOrderRepository<T> { }\npublic delegate void OrderHandler(Order o);\npublic enum State { A }\nclass OrderLine { }\n" },
    { path: "c.cs", text: "public partial class Order { }\n" },
  ];

  it("finds classes, records, interfaces, delegates and enums, every file that declares one", () => {
    expect(declarationsOf(["Order", "Money", "IOrderRepository", "OrderHandler", "State"], sources)).toEqual([
      { name: "Order", path: "a.cs" },
      { name: "Order", path: "c.cs" },
      { name: "Money", path: "a.cs" },
      { name: "IOrderRepository", path: "b.cs" },
      { name: "OrderHandler", path: "b.cs" },
      { name: "State", path: "b.cs" },
    ]);
  });

  it("matches whole names only and skips names that are not identifiers", () => {
    expect(declarationsOf(["Orde", "Line", "List", "a.b"], sources)).toEqual([]);
  });
});

describe("declarationsOf delegates (T-0112)", () => {
  it("does not take an anonymous delegate's body for a declaration", () => {
    expect(declarationsOf(["Foo"], [{ path: "x.cs", text: "var x = delegate { Foo(); };" }])).toEqual([]);
  });
});

describe("overwriteQuestion (T-0117, D-201)", () => {
  it("counts the files that exist", () => {
    expect(overwriteQuestion(1, 12)).toBe("1 file already exists (of 12 to generate). Overwrite it?");
    expect(overwriteQuestion(3, 12)).toBe("3 files already exist (of 12 to generate). Overwrite them?");
  });
});

describe("safePath (T-0117)", () => {
  it("accepts relative paths inside the folder only", () => {
    expect(safePath("Shop/Orders/Order.cs")).toBe(true);
    expect(safePath("Order{T}.cs")).toBe(true);
    for (const bad of ["", "../x.cs", "a/../../x.cs", "/x.cs", "C:/x.cs", "a\\b.cs", "a//b.cs", "./x.cs"]) {
      expect(safePath(bad), bad).toBe(false);
    }
  });
});
