import type { Box, MemberSpec } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { menuFor } from "../src/commands";
import { constructorName, draftOf, formEdit, formKinds, kindsOf, newDraft, optionsFor, preview, problemOf, specOf, typeChoices, typeText } from "../src/memberSpecForm";
import { abstractFactory, NS } from "./fixture";

const box = (kind: Box["kind"], shape?: Box["shape"], memberKinds?: Box["memberKinds"]): Box => ({
  id: "S.T",
  kind,
  header: { name: "T", italic: false, underline: false },
  bounds: { x: 0, y: 0, width: 100, height: 60 },
  positioned: true,
  sized: false,
  collapsed: false,
  compartments: [],
  source: { start: { line: 0, character: 0 }, end: { line: 0, character: 0 } },
  access: "public",
  ...(shape === undefined ? {} : { shape }),
  ...(memberKinds === undefined ? {} : { memberKinds }),
});

describe("member form", () => {
  it("defaults to a public property { get; set; } (D-146)", () => {
    const draft = newDraft(box("class", "class"));
    expect(specOf({ ...draft, name: "Name" }, box("class", "class"))).toEqual({ kind: "property", name: "Name", access: "public", type: "string", accessors: "getSet" });
  });

  it("presets the kind from the + and falls back to what the box allows", () => {
    expect(newDraft(box("class", "class"), "method")).toMatchObject({ kind: "method", type: "void" });
    expect(newDraft(box("enum", undefined, ["literal"]), "property").kind).toBe("literal");
    expect(newDraft(box("interface", "interface"), "field").kind).toBe("property");
  });

  it("uses the model's member kinds", () => {
    expect(kindsOf(box("class", "class", ["method"]))).toEqual(["method"]);
    expect(kindsOf(box("interface", "interface"))).toEqual(["property", "method", "event"]);
  });

  it("shows only valid options per box kind", () => {
    expect(optionsFor(box("interface", "interface"), "method")).toMatchObject({ access: false, modifiers: [] });
    expect(optionsFor(box("class", "abstractClass"), "method").modifiers).toContain("abstract");
    expect(optionsFor(box("class", "class"), "method").modifiers).not.toContain("abstract");
    expect(optionsFor(box("struct", "struct"), "property").modifiers).toEqual(["none", "override"]);
    expect(optionsFor(box("class", "staticClass"), "field")).toMatchObject({ staticLocked: true, modifiers: [] });
    expect(optionsFor(box("class", "class"), "field")).toMatchObject({ isReadonly: true, modifiers: [], multiplicity: true });
    expect(optionsFor(box("enum"), "literal")).toMatchObject({ type: false, access: false, isStatic: false });
  });

  it("keeps only the fields the kind uses", () => {
    const b = box("class", "class");
    const draft = { ...newDraft(b), kind: "method" as const, name: "Run", type: "bool", multiplicity: "many" as const, isReadonly: true, parameters: [{ name: "n", type: "int" }] };
    expect(specOf(draft, b)).toEqual({ kind: "method", name: "Run", access: "public", type: "bool", parameters: [{ name: "n", type: "int" }] });
  });

  it("forces static in a static class and drops modifiers on static members", () => {
    const s = box("class", "staticClass");
    expect(specOf({ ...newDraft(s), name: "A" }, s).isStatic).toBe(true);
    const c = box("class", "class");
    expect(specOf({ ...newDraft(c), name: "A", isStatic: true, modifier: "virtual" }, c).modifier).toBeUndefined();
  });

  it("previews the line", () => {
    const b = box("class", "class");
    expect(preview({ ...newDraft(b), name: "Lines", type: "Line", multiplicity: "many", accessors: "get" }, b)).toBe("public List<Line> Lines { get; }");
    expect(preview({ ...newDraft(b), kind: "method", name: "Add", type: "void", parameters: [{ name: "x", type: "int" }] }, b)).toBe("public void Add(int x);");
    expect(preview({ ...newDraft(b), kind: "field", name: "_n", access: "private", type: "int", isReadonly: true, multiplicity: "zeroOrOne" }, b)).toBe("private readonly int? _n;");
    expect(preview({ ...newDraft(box("interface", "interface")), kind: "event", name: "Changed", type: "Action" }, box("interface", "interface"))).toBe("event Action Changed;");
  });

  it("checks names and parameters before sending", () => {
    const b = box("class", "class");
    expect(problemOf(newDraft(b), b)).toBe("Enter a name.");
    expect(problemOf({ ...newDraft(b), name: "1x" }, b)).toContain("not a valid name");
    expect(problemOf({ ...newDraft(b), name: "A", type: " " }, b)).toBe("Choose a type.");
    expect(problemOf({ ...newDraft(b), kind: "method", name: "M", parameters: [{ name: "a", type: "int" }, { name: "a", type: "int" }] }, b)).toContain("Two parameters");
    expect(problemOf({ ...newDraft(b), name: "Ok" }, b)).toBeUndefined();
  });

  it("offers the diagram's types, then primitives", () => {
    expect(typeChoices(["Order", "int", "Line"]).slice(0, 4)).toEqual(["Line", "Order", "string", "int"]);
  });

  it("sends addMember for a new member and editMember only when something changed", () => {
    const b = box("class", "class");
    expect(formEdit({ ...newDraft(b), name: "A" }, b)).toMatchObject({ kind: "addMember", box: "S.T", member: { name: "A" } });
    const spec: MemberSpec = { kind: "property", name: "A", access: "protectedInternal", type: "int", accessors: "getSet" };
    const draft = draftOf(spec, b);
    expect(draft.access).toBe("protected");
    expect(formEdit(draft, b, { id: "S.T::A", spec })).toBeUndefined();
    expect(formEdit({ ...draft, name: "B" }, b, { id: "S.T::A", spec })).toEqual({ kind: "editMember", member: "S.T::A", spec: { ...spec, name: "B" } });
  });

  it("puts Add Member, Edit Member and Delete Member in the menus", () => {
    const model = abstractFactory();
    const application = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const labels = (id: string | undefined, part: string) => menuFor(model, id === undefined ? undefined : { id, part }, { x: 0, y: 0 }).map((e) => (e === "separator" ? "-" : e.label));
    expect(labels(application.id, "box")).toContain("Add Member…");
    const line = application.compartments.flatMap((c) => c.lines).find((l) => l.spec !== undefined)!;
    expect(labels(line.id, "member")).toEqual(expect.arrayContaining(["Edit Member…", "Delete Member"]));
    const edge = model.edges.find((e) => e.spec !== undefined)!;
    expect(labels(edge.id, "segment:0")).toEqual(expect.arrayContaining(["Edit Member…", "Delete Member"]));
  });
});

describe("member form review fixes", () => {
  it("keeps a modifier the form does not offer", () => {
    const record = box("record", "record");
    const spec: MemberSpec = { kind: "method", name: "M", access: "public", type: "void", modifier: "abstract", parameters: [] };
    expect(formEdit(draftOf(spec, record), record, { id: "S.T::M()", spec })).toBeUndefined();
    expect(optionsFor({ ...record, header: { ...record.header, italic: true } }, "method").modifiers).toContain("abstract");
  });

  it("previews written collections without wrapping them again", () => {
    expect(typeText("List<Line>", "many")).toBe("List<Line>");
    expect(typeText("Order[]", "many")).toBe("Order[]");
    expect(typeText("List<Line>", "one")).toBe("Line");
    expect(typeText("Line?", "zeroOrOne")).toBe("Line?");
    expect(typeText("Line", "many")).toBe("List<Line>");
  });

  it("changes only the value type of a dictionary (T-0161)", () => {
    expect(typeText("Dictionary<string, Line>", "many")).toBe("Dictionary<string, List<Line>>");
    expect(typeText("Dictionary<(string idA, int idB), Line>", "many")).toBe("Dictionary<(string idA, int idB), List<Line>>");
    expect(typeText("IReadOnlyDictionary<string, Line[]>?", "zeroOrOne")).toBe("IReadOnlyDictionary<string, Line>?");
    expect(typeText("SortedList<int, HashSet<Line>>", "zeroOrOne")).toBe("SortedList<int, Line>");
    expect(typeText("SortedList<int, HashSet<Line>>", "many")).toBe("SortedList<int, HashSet<Line>>");
    expect(typeText("ILookup<int, Line>", "many")).toBe("ILookup<int, Line>");
    expect(typeText("ILookup<int, Line>", "zeroOrOne")).toBe("Dictionary<int, Line>");
    expect(typeText("System.Linq.ILookup<int, Line>", "zeroOrOne")).toBe("global::System.Collections.Generic.Dictionary<int, Line>");
    expect(typeText("Dictionary<int, List<IEnumerable<Line?>>>", "zeroOrOne")).toBe("Dictionary<int, Line>");
    expect(typeText("Dictionary<int, Line?>", "zeroOrOne")).toBe("Dictionary<int, Line>");
    expect(typeText("global::System.Collections.Generic.Dictionary<string, Line>", "many")).toBe("global::System.Collections.Generic.Dictionary<string, List<Line>>");
    expect(typeText("Dictionary<string, Line>", "one")).toBe("Dictionary<string, Line>");
  });

  it("previews the original access", () => {
    const b = box("class", "class");
    const spec: MemberSpec = { kind: "field", name: "_a", access: "protectedInternal", type: "int" };
    expect(preview(draftOf(spec, b), b, spec)).toBe("protected internal int _a;");
  });

  describe("constructors (D-184)", () => {
    const kinds: Box["memberKinds"] = ["field", "property", "constructor", "method", "event"];
    const generic = { ...box("class", "class", kinds), id: "S.Repo`1", header: { name: "Repo<T>", italic: false, underline: false } };

    it("show only access and parameters; the name is the type's without type parameters", () => {
      const options = optionsFor(generic, "constructor");
      expect(options).toMatchObject({ name: false, access: true, type: false, multiplicity: false, isStatic: false, modifiers: [], parameters: true, accessors: false, isReadonly: false });
      const draft = { ...newDraft(generic, "constructor"), name: "ignored", parameters: [{ name: "id", type: "int" }] };
      expect(constructorName(generic)).toBe("Repo");
      // The header is not the name: type visibility and nested types.
      expect(constructorName({ ...generic, id: "S.Order", header: { ...generic.header, name: "+ Order" } })).toBe("Order");
      expect(constructorName({ ...generic, id: "S.Outer`1.Inner", header: { ...generic.header, name: "Outer<T>.Inner" } })).toBe("Inner");
      expect(specOf(draft, generic)).toEqual({ kind: "constructor", name: "Repo", access: "public", parameters: [{ name: "id", type: "int" }] });
      expect(problemOf({ ...draft, name: "" }, generic)).toBeUndefined();
      expect(preview(draft, generic)).toBe("public Repo(int id);");
    });

    it("an existing member keeps to or away from constructor", () => {
      const ctor: MemberSpec = { kind: "constructor", name: "T", access: "public", parameters: [] };
      const method: MemberSpec = { kind: "method", name: "M", access: "public", type: "void", parameters: [] };
      const b = box("class", "class", kinds);
      expect(formKinds(b)).toEqual(kinds);
      expect(formKinds(b, ctor)).toEqual(["constructor"]);
      expect(formKinds(b, method)).toEqual(["field", "property", "method", "event"]);
    });

    it("an edited constructor sends access and parameters; unchanged sends nothing", () => {
      const ctor: MemberSpec = { kind: "constructor", name: "T", access: "public", parameters: [{ name: "a", type: "int" }] };
      const b = box("class", "class", kinds);
      const existing = { id: "S.T::T(int)", spec: ctor };
      expect(formEdit(draftOf(ctor, b), b, existing)).toBeUndefined();
      expect(formEdit({ ...draftOf(ctor, b), access: "protected" }, b, existing)).toEqual({ kind: "editMember", member: "S.T::T(int)", spec: { ...ctor, access: "protected" } });
    });
  });
});
