import type { CanvasEdit } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { menuFor, type MenuEntry } from "../src/commands";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const at = { x: 10, y: 20 };

const labels = (entries: MenuEntry[]) => entries.map((e) => (e === "separator" ? "-" : e.label));
const actions = (entries: MenuEntry[]) => entries.flatMap((e) => (e === "separator" ? [] : "swatches" in e ? e.swatches.map((s) => s.action) : "items" in e ? e.items.map((i) => i.action) : [e.action]));
const edits = (entries: MenuEntry[]): CanvasEdit[] =>
  actions(entries).flatMap((a) => (a.kind === "edit" ? [a.edit] : a.kind === "prompt" ? [a.edit("text")] : []));

describe("menuFor", () => {
  it("boxes: go to code, note, collapse, size, colours, hide", () => {
    const app = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const menu = menuFor(model, { id: app.id, part: "box" }, at);
    expect(labels(menu)).toContain("Collapse");
    expect(labels(menu)).toContain("Reset Size");
    expect(actions(menu)).toContainEqual({ kind: "rename", box: app.id }); // D-183
    expect(actions(menu)).toContainEqual({ kind: "typeParameters", box: app.id }); // T-0165
    expect(menu[0]).toEqual({ label: "Go to Code", action: { kind: "message", message: { type: "openAsCode", range: app.source } } });
    const kinds = edits(menu).map((e) => e.kind);
    expect(kinds).toEqual(expect.arrayContaining(["addNote", "setCollapsed", "resetSize", "setColor", "hide"]));
    expect(edits(menu)).toContainEqual({ kind: "setColor", box: app.id });
    expect(edits(menu)).toContainEqual({ kind: "addNote", owner: app.id, text: "text", x: 10, y: 20 });
  });

  it("box colours sit in one submenu, a grid of 8 swatches with the current one checked (D-99)", () => {
    const button = model.boxes.find((b) => b.fill?.toLowerCase() === "aliceblue")!;
    const menu = menuFor(model, { id: button.id, part: "box" }, at);
    const colour = menu.filter((e) => e !== "separator" && "swatches" in e);
    expect(colour).toHaveLength(1);
    expect(labels(menu).filter((l) => l.startsWith("Colour"))).toEqual(["Colour"]);
    const swatches = (colour[0] as { swatches: { name: string; checked: boolean }[] }).swatches;
    expect(swatches).toHaveLength(8);
    expect(swatches.filter((s) => s.checked).map((s) => s.name)).toEqual(["Blue"]);
  });

  it("boxes, member lines and member edges have an Accessibility submenu with the current value checked (D-107)", () => {
    const submenu = (menu: MenuEntry[]) => {
      const found = menu.filter((e) => e !== "separator" && "items" in e && e.label === "Accessibility");
      expect(found).toHaveLength(1);
      return (found[0] as { items: { label: string; checked: boolean; action: unknown }[] }).items;
    };
    const app = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const boxItems = submenu(menuFor(model, { id: app.id, part: "box" }, at));
    expect(boxItems.map((i) => i.label)).toEqual(["Public", "Private", "Protected", "Internal"]);
    expect(boxItems.filter((i) => i.checked).map((i) => i.label)).toEqual([app.access === "public" ? "Public" : "Internal"]);
    expect(boxItems[2]!.action).toEqual({ kind: "edit", edit: { kind: "setAccess", element: app.id, access: "protected" } });

    const line = app.compartments.flatMap((c) => c.lines)[0]!;
    expect(submenu(menuFor(model, { id: line.id, part: "member" }, at))[0]!.action).toEqual({ kind: "edit", edit: { kind: "setAccess", element: line.id, access: "public" } });

    const edge = model.edges.find((e) => e.access !== undefined)!;
    const edgeItems = submenu(menuFor(model, { id: edge.id, part: "edge" }, at));
    expect(edgeItems[0]!.action).toEqual({ kind: "edit", edit: { kind: "setAccess", element: edge.member, access: "public" } });
  });

  it("boxes with a shape have a Kind submenu; enums do not (D-103)", () => {
    const app = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const kind = menuFor(model, { id: app.id, part: "box" }, at).find((e) => e !== "separator" && "items" in e && e.label === "Kind") as
      | { items: { label: string; checked: boolean; action: unknown }[] }
      | undefined;
    expect(kind?.items.map((i) => i.label)).toEqual(["Class", "Abstract Class", "Static Class", "Interface", "Struct", "Record", "Record Struct"]);
    expect(kind?.items.filter((i) => i.checked).map((i) => i.label)).toEqual(["Class"]);
    expect(kind?.items[5]!.action).toEqual({ kind: "edit", edit: { kind: "setTypeKind", box: app.id, shape: "record" } });

    const asEnum = {
      ...model,
      boxes: model.boxes.map((b) => {
        if (b.id !== app.id) {
          return b;
        }

        const { shape: _, ...rest } = b;
        return { ...rest, kind: "enum" as const };
      }),
    };
    expect(labels(menuFor(asEnum, { id: app.id, part: "box" }, at))).not.toContain("Kind");
  });

  it("protected internal shows as protected; interface members have no Accessibility", () => {
    const app = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const odd = { ...model, boxes: model.boxes.map((b) => (b.id === app.id ? { ...b, access: "protectedInternal" as const } : b)) };
    const menu = menuFor(odd, { id: app.id, part: "box" }, at);
    const items = (menu.find((e) => e !== "separator" && "items" in e && e.label === "Accessibility") as { items: { label: string; checked: boolean }[] }).items;
    expect(items.filter((i) => i.checked).map((i) => i.label)).toEqual(["Protected"]);

    const iface = model.boxes.find((b) => b.kind === "interface" && b.compartments.length > 0)!;
    const line = iface.compartments.flatMap((c) => c.lines)[0]!;
    expect(labels(menuFor(model, { id: line.id, part: "member" }, at))).not.toContain("Accessibility");
  });

  it("a box offers Show for its own hidden members only", () => {
    const hidden = [
      { id: `${NS}Application::_button`, name: "Application._button" },
      { id: `${NS}ApplicationConfigurator::Main()`, name: "ApplicationConfigurator.Main()" },
      { id: `${NS}Secret`, name: "Secret" },
    ];
    const menu = menuFor({ ...model, hidden }, { id: `${NS}Application`, part: "box" }, at);
    expect(labels(menu).slice(-3)).toEqual(["Show Application._button", "Hide", "Delete Type"]);
    expect(edits(menu)).toContainEqual({ kind: "show", element: `${NS}Application::_button` });
  });

  it("a member listed because of NoEdge offers Show as … (D-90)", () => {
    const box = model.boxes[0]!;
    const line = { ...box.compartments[0]!.lines[0]!, noEdge: true as const };
    const withLine = { ...model, boxes: [{ ...box, compartments: [{ ...box.compartments[0]!, lines: [line] }] }, ...model.boxes.slice(1)] };
    const menu = menuFor(withLine, { id: line.id, part: "member" }, at);
    expect(labels(menu)).toEqual(expect.arrayContaining(["Show as Association", "Show as Aggregation", "Show as Composition", "Hide Member"]));
    expect(edits(menu)).toContainEqual({ kind: "setEdgeKind", edge: line.id, edgeKind: "composition" });
  });

  it("a collapsed box offers Expand", () => {
    const config = model.boxes.find((b) => b.id === `${NS}AppConfig`)!;
    expect(labels(menuFor(model, { id: config.id, part: "box" }, at))).toContain("Expand");
  });

  it("member edges: reset route / anchors, edge kinds, hide member", () => {
    const aggregation = model.edges.find((e) => e.id === `aggregation:${NS}Application::_button`)!;
    const menu = menuFor(model, { id: aggregation.id, part: "segment:0" }, at);
    expect(labels(menu)).toEqual(expect.arrayContaining(["Reset Route", "Reset Start", "Association", "Aggregation ✓", "Composition", "No Edge", "Hide Member"]));
    expect(edits(menu)).toContainEqual({ kind: "setEdgeKind", edge: aggregation.id, edgeKind: "composition" });
    expect(edits(menu)).toContainEqual({ kind: "hide", element: aggregation.member });
  });

  it("type-level edges have no kind entries; inheritance edges offer Remove Base Type (D-177)", () => {
    const realization = model.edges.find((e) => e.id === `realization:${NS}WinFactory->IGuiFactory`)!;
    const menu = menuFor(model, { id: realization.id, part: "segment:0" }, at);
    expect(edits(menu).map((e) => e.kind)).toEqual(["resetRoute", "resetAnchor", "removeBaseType"]);
    expect(labels(menu).slice(-2)).toEqual(["-", "Remove Base Type"]);
    expect(edits(menu).at(-1)).toEqual({ kind: "removeBaseType", edge: realization.id });
    const dependency = model.edges.find((e) => e.kind === "dependency")!;
    expect(labels(menuFor(model, { id: dependency.id, part: "segment:0" }, at))).not.toContain("Remove Base Type");
  });

  it("boxes offer Delete Type last", () => {
    const box = model.boxes[0]!;
    expect(edits(menuFor(model, { id: box.id, part: "box" }, at)).at(-1)).toEqual({ kind: "deleteType", box: box.id });
  });

  it("notes: edit text and delete", () => {
    const note = model.notes[0]!;
    expect(edits(menuFor(model, { id: note.id, part: "note" }, at))).toEqual([{ kind: "setNoteText", note: note.id, text: "text" }, { kind: "deleteNote", note: note.id }]);
  });

  it("members: go to code, note, hide", () => {
    const line = model.boxes[0]!.compartments[0]!.lines[0]!;
    expect(edits(menuFor(model, { id: line.id, part: "member" }, at))).toEqual([{ kind: "addNote", owner: line.id, text: "text", x: 10, y: 20 }, { kind: "deleteMember", member: line.id }, { kind: "hide", element: line.id }]);
  });

  it("background: file note, fit, show hidden, settings, open as code, export", () => {
    const menu = menuFor({ ...model, hidden: [{ id: `${NS}Secret`, name: "Secret" }] }, undefined, at);
    expect(labels(menu)).toEqual(["Add Note…", "Fit to Window", "Arrange All", "-", "Show Secret", "-", "Diagram Settings…", "Open as Code", "Export as SVG…", "Export as Mermaid…"]);
    expect(edits(menu)).toEqual([{ kind: "addNote", owner: "file", text: "text", x: 10, y: 20 }, { kind: "arrange" }, { kind: "show", element: `${NS}Secret` }]);
    expect(menu.at(-2)).toEqual({ label: "Export as SVG…", action: { kind: "message", message: { type: "export", format: "svg" } } });
    expect(menu.at(-1)).toEqual({ label: "Export as Mermaid…", action: { kind: "message", message: { type: "export", format: "mermaid" } } });
  });

  it("offers Arrange All on the background and Arrange Selection with two or more boxes selected (T-0111)", () => {
    expect(edits(menuFor(model, undefined, at))).toContainEqual({ kind: "arrange" });
    const [a, b] = model.boxes;
    const selected = new Set([a!.id, b!.id]);
    const menu = menuFor(model, { id: a!.id, part: "box" }, at, selected);
    expect(menu[0]).toEqual({ label: "Arrange Selection", action: { kind: "edit", edit: { kind: "arrange", boxes: [a!.id, b!.id] } } });
    // Not with one box, and not on a box outside the selection.
    expect(labels(menuFor(model, { id: a!.id, part: "box" }, at, new Set([a!.id])))).not.toContain("Arrange Selection");
    expect(labels(menuFor(model, { id: model.boxes[2]!.id, part: "box" }, at, selected))).not.toContain("Arrange Selection");
  });

  it("offers Add Referenced Type… on a box that names undeclared types (T-0112)", () => {
    const app = model.boxes[0]!;
    const withRefs = { ...model, boxes: model.boxes.map((b) => (b.id === app.id ? { ...b, references: ["Money"] } : b)) };
    const entry = menuFor(withRefs, { id: app.id, part: "box" }, at).find((e) => e !== "separator" && e.label === "Add Referenced Type…");
    expect(entry).toEqual({ label: "Add Referenced Type…", action: { kind: "message", message: { type: "pullIn", box: app.id } } });
    expect(labels(menuFor({ ...model, boxes: model.boxes.map(({ references: _, ...b }) => b) }, { id: app.id, part: "box" }, at))).not.toContain("Add Referenced Type…");
  });
});
