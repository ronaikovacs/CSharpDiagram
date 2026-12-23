import { describe, expect, it } from "vitest";
import { DEFAULT_METRICS, headerHeight, renderModel } from "../src/render";
import { kindsOf } from "../src/memberSpecForm";
import { isCorner } from "../src/routeEditing";
import { CANVAS_CSS } from "../src/styles";
import { findAll, h, pathData, toMarkup, type SvgNode } from "../src/svg";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const byPart = (root: SvgNode, part: string) => findAll(root, (n) => n.attrs["data-part"] === part);
const byClass = (root: SvgNode, cls: string) => findAll(root, (n) => String(n.attrs.class ?? "").split(" ").includes(cls));

describe("renderModel", () => {
  const root = renderModel(model, { metrics: DEFAULT_METRICS });

  it("draws every box, edge and note once, edges below boxes below notes", () => {
    const groups = findAll(root, (n) => n.tag === "g" && ["csd-edges", "csd-boxes", "csd-notes"].includes(String(n.attrs.class)));
    expect(groups.map((g) => g.attrs.class)).toEqual(["csd-edges", "csd-boxes", "csd-notes"]);
    expect(byClass(root, "csd-box")).toHaveLength(model.boxes.length);
    expect(byClass(root, "csd-edge")).toHaveLength(model.edges.length);
    expect(byClass(root, "csd-note")).toHaveLength(model.notes.length);
  });

  it("draws one centred line per qualifier (T-0160)", () => {
    const edge = { ...model.edges[0]!, qualifier: { lines: ["idA : string", "idB : int"], bounds: { x: 10, y: -20, width: 90, height: 40 }, parts: [] } };
    const root = renderModel({ ...model, edges: [edge] }, { metrics: DEFAULT_METRICS });
    expect(byClass(root, "csd-qualifier")).toHaveLength(1);
    const lines = findAll(root, (n) => n.tag === "text" && edge.qualifier.lines.includes(n.text ?? ""));
    expect(lines.map((n) => [n.text, Number(n.attrs.x), Number(n.attrs.y)])).toEqual([["idA : string", 55, -6], ["idB : int", 55, 14]]);
  });

  it("puts a diamond beyond the qualifier box", () => {
    const edge = { ...model.edges[0]!, kind: "composition" as const, points: [{ x: 10, y: 0 }, { x: 200, y: 0 }], qualifier: { lines: ["key : int"], bounds: { x: 10, y: -10, width: 90, height: 20 }, parts: [] } };
    const markers = (points: { x: number; y: number }[]) => findAll(renderModel({ ...model, edges: [{ ...edge, points }] }, { metrics: DEFAULT_METRICS }), (n) => n.attrs["marker-start"] !== undefined).map((n) => n.attrs.d);
    expect(markers(edge.points)).toEqual([pathData([{ x: 100, y: 0 }, { x: 200, y: 0 }])]);
    expect(markers([{ x: 10, y: 0 }, { x: 60, y: 0 }, { x: 200, y: 0 }, { x: 200, y: 50 }])).toEqual([pathData([{ x: 100, y: 0 }, { x: 200, y: 0 }])]);
    expect(markers([{ x: 10, y: 0 }, { x: 60, y: 0 }])).toEqual([pathData([{ x: 10, y: 0 }, { x: 60, y: 0 }])]);
  });

  it("draws the template box and keeps it at the corner while the box is moved or resized", () => {
    const box = { ...model.boxes[0]!, bounds: { x: 0, y: 0, width: 100, height: 40 }, template: { lines: ["T : IEntity", "U"], bounds: { x: 62, y: -30, width: DEFAULT_METRICS.padding + 38, height: 34 } } };
    const at = (bounds?: { x: number; y: number; width: number; height: number }) => {
      const root = renderModel({ ...model, boxes: [box], edges: [] }, { metrics: DEFAULT_METRICS, ...(bounds === undefined ? {} : { provisional: { boxes: new Map([[box.id, bounds]]) } }) });
      expect(findAll(root, (n) => n.attrs.class === "csd-template-text").map((n) => n.text)).toEqual(["T : IEntity", "U"]);
      const rect = findAll(root, (n) => n.attrs.class === "csd-template")[0]!;
      return [rect.attrs.x, rect.attrs.y].map(Number);
    };
    expect(at()).toEqual([62, -30]);
    expect(at({ x: 10, y: 20, width: 100, height: 40 })).toEqual([72, -10]);
    expect(at({ x: 0, y: 0, width: 150, height: 80 })).toEqual([112, -30]);
    expect(at({ x: 0, y: 0, width: 40, height: 40 })).toEqual([32, -30]); // never over the middle
  });

  it("draws headers with stereotypes and every member line at its baseline", () => {
    const factory = model.boxes.find((b) => b.id === `${NS}IGuiFactory`)!;
    const headers = byPart(root, "header").filter((n) => n.attrs["data-id"] === factory.id);
    expect(headers.map((n) => n.text)).toEqual(["«interface»", "IGuiFactory"]);
    for (const n of headers) {
      expect(Number(n.attrs.y)).toBeGreaterThan(factory.bounds.y);
      expect(Number(n.attrs.y)).toBeLessThan(factory.bounds.y + headerHeight(factory));
    }

    const members = byPart(root, "member");
    const lines = model.boxes.flatMap((b) => (b.collapsed ? [] : b.compartments.flatMap((c) => c.lines.map((l) => ({ b, l })))));
    expect(members).toHaveLength(lines.length);
    for (const { b, l } of lines) {
      const node = members.find((m) => m.attrs["data-id"] === l.id)!;
      expect(node.text).toBe(l.text);
      expect(Number(node.attrs.y)).toBeCloseTo(b.bounds.y + l.baseline, 2);
      expect(Number(node.attrs.x)).toBeCloseTo(b.bounds.x + DEFAULT_METRICS.padding, 2);
    }
  });

  it("uses the markers and dashes of diagram-contract 4.2", () => {
    const line = (id: string) => findAll(root, (n) => n.attrs["data-id"] === id && n.tag === "g")[0]!.children[0]!;
    const realization = line(`realization:${NS}WinFactory->IGuiFactory`);
    expect(realization.attrs["marker-end"]).toBe("url(#csd-triangle)");
    expect(realization.attrs.class).toContain("csd-dashed");
    const aggregation = line(`aggregation:${NS}Application::_button`);
    expect(aggregation.attrs["marker-start"]).toBe("url(#csd-diamond)");
    expect(aggregation.attrs.class).not.toContain("csd-dashed");
    const dependency = line(`dependency:${NS}IGuiFactory->IButton`);
    expect(dependency.attrs["marker-end"]).toBe("url(#csd-arrow)");
    expect(line(`association:${NS}Application::_factory`).attrs["marker-end"]).toBe("url(#csd-arrow)"); // D-185
    expect(aggregation.attrs["marker-end"]).toBeUndefined();
  });

  it("gives every segment a hit target and only role names a label target", () => {
    const segments = model.edges.reduce((sum, e) => sum + e.points.length - 1, 0);
    expect(findAll(root, (n) => String(n.attrs["data-part"] ?? "").startsWith("segment:"))).toHaveLength(segments);
    const roleNames = model.edges.flatMap((e) => e.labels.filter((l) => l.role === "roleName"));
    expect(byPart(root, "label")).toHaveLength(roleNames.length);
  });

  it("draws notes line by line with their connectors", () => {
    const file = model.notes.find((n) => n.id === "note:file#0")!;
    const texts = byPart(root, "note").filter((n) => n.tag === "text" && n.attrs["data-id"] === file.id);
    expect(texts.map((t) => t.text)).toEqual(file.text.split("\n"));
    expect(byClass(root, "csd-note-connector")).toHaveLength(model.notes.filter((n) => n.connector !== undefined).length);
  });

  it("a dragged note moves its connector's note end (last point), not the owner end", () => {
    const note = model.notes.find((n) => n.connector !== undefined)!;
    const moved = { ...note.bounds, x: note.bounds.x + 40, y: note.bounds.y + 30 };
    const dragged = renderModel(model, { metrics: DEFAULT_METRICS, provisional: { notes: new Map([[note.id, moved]]) } });
    const connector = byClass(dragged, "csd-note-connector").find((n) => findAll(dragged, (g) => g.tag === "g" && g.attrs["data-id"] === note.id && g.children.includes(n)).length > 0)!;
    const first = note.connector![0]!;
    const last = note.connector!.at(-1)!;
    expect(connector.attrs.d).toMatch(new RegExp(`^M${first.x},${first.y} `));
    expect(String(connector.attrs.d).endsWith(`${last.x + 40},${last.y + 30}`)).toBe(true);
  });

  it("shows handles only for selected elements", () => {
    const edge = model.edges.find((e) => e.points.length > 2)!;
    const selected = renderModel(model, { metrics: DEFAULT_METRICS, selection: new Set([`${NS}IGuiFactory`, edge.id]) });
    expect(byPart(root, "resize")).toHaveLength(0);
    expect(byPart(selected, "resize")).toHaveLength(1);
    expect(findAll(selected, (n) => String(n.attrs["data-part"] ?? "").startsWith("corner:"))).toHaveLength(edge.points.filter((_, i) => isCorner(edge.points, i)).length);
    expect(byPart(selected, "end:from").filter((n) => n.attrs.class === "csd-handle csd-end")).toHaveLength(1);
  });

  it("draws the + icons on every box that takes members, selected or not; CSS shows them on hover (T-0106)", () => {
    const plus = (r: SvgNode) => findAll(r, (n) => n.tag === "g" && n.attrs.class === "csd-add-member");
    const takers = model.boxes.filter((b) => kindsOf(b).length > 0);
    expect(takers.length).toBeGreaterThan(0);
    expect(new Set(plus(root).map((n) => n.attrs["data-id"]))).toEqual(new Set(takers.map((b) => b.id)));
    for (const g of plus(root)) {
      expect(g.children.filter((c) => c.tag !== "title").every((c) => c.attrs.class === "csd-handle-add")).toBe(true);
    }
  });

  it("marks the diagram while a drag is in progress, not while an edit's result is awaited (T-0106)", () => {
    expect(String(root.attrs.class)).not.toContain("csd-dragging");
    const awaited = renderModel(model, { metrics: DEFAULT_METRICS, provisional: { boxes: new Map() } });
    expect(String(awaited.attrs.class)).not.toContain("csd-dragging");
    const dragged = renderModel(model, { metrics: DEFAULT_METRICS, dragging: true });
    expect(String(dragged.attrs.class)).toContain("csd-dragging");
  });

  it("styles the + icons: shown on hover or selection, gone while dragging, placing or greyed (T-0106)", () => {
    expect(CANVAS_CSS).toContain(".csd-box:hover .csd-add-member, .csd-box.csd-selected .csd-add-member { opacity: 1; }");
    expect(CANVAS_CSS).toContain(".csd-dragging .csd-add-member, .csd-greyed .csd-add-member, .csd-placing .csd-add-member { display: none; }");
  });

  it("draws the shared end of two realizations once, with the arrow head on a stroke-less carrier (T-0105)", () => {
    const carriers = byClass(root, "csd-marker-carrier");
    expect(carriers.length).toBeGreaterThan(0);
    for (const c of carriers) {
      expect(c.attrs["marker-end"] ?? c.attrs["marker-start"]).toBeDefined();
    }
  });

  it("draws a selected line last and whole, so its highlight covers the shared part (T-0105)", () => {
    const group = byClass(root, "csd-edge").find((g) => g.children.some((c) => c.attrs.class === "csd-line csd-marker-carrier"))!;
    const edge = model.edges.find((e) => e.id === group.attrs["data-id"])!;
    const selected = renderModel(model, { metrics: DEFAULT_METRICS, selection: new Set([edge.id]) });
    const groups = byClass(selected, "csd-edge");
    const last = groups[groups.length - 1]!;
    expect(last.attrs["data-id"]).toBe(edge.id);
    expect(last.children.filter((c) => c.attrs.class === "csd-line csd-dashed")[0]!.attrs.d).toBe(pathData(edge.points));
  });

  it("every edge has invisible end targets above the boxes, under the visible handles (D-91)", () => {
    const top = byClass(renderModel(model, { metrics: DEFAULT_METRICS }), "csd-content")[0]!.children.at(-1)!;
    const ends = findAll(top, (n) => n.attrs.class === "csd-end-hit" && n.tag === "circle");
    expect(ends).toHaveLength(2 * model.edges.length);
    expect(ends.filter((n) => n.attrs["data-part"] === "end:to")).toHaveLength(model.edges.length);
    const selected = byClass(renderModel(model, { metrics: DEFAULT_METRICS, selection: new Set([model.edges.at(-1)!.id]) }), "csd-content")[0]!.children.at(-1)!;
    const classes = selected.children.map((n) => n.attrs.class);
    expect(classes.lastIndexOf("csd-end-hit")).toBeLessThan(classes.indexOf("csd-handle csd-end"));
  });

  it("an end target covers the whole marker (D-91)", () => {
    const edge = model.edges.find((e) => e.kind === "realization")!;
    const top = byClass(renderModel(model, { metrics: DEFAULT_METRICS }), "csd-content")[0]!.children.at(-1)!;
    const bands = findAll(top, (n) => n.tag === "path" && n.attrs.class === "csd-end-hit" && n.attrs["data-id"] === edge.id);
    expect(bands).toHaveLength(1);
    expect(bands[0]!.attrs["data-part"]).toBe("end:to");
    expect(bands[0]!.attrs["stroke-width"]).toBe(16);
    const [end, before] = [edge.points.at(-1)!, edge.points.at(-2)!];
    const length = Math.hypot(before.x - end.x, before.y - end.y);
    const tip = { x: end.x + ((before.x - end.x) / length) * 12, y: end.y + ((before.y - end.y) / length) * 12 };
    expect(bands[0]!.attrs.d).toBe(pathData([end, tip]));

    // A source marker (diamond, 16 × 10) runs from the first point towards the second.
    const aggregation = model.edges.find((e) => e.kind === "aggregation")!;
    const diamond = findAll(top, (n) => n.tag === "path" && n.attrs.class === "csd-end-hit" && n.attrs["data-id"] === aggregation.id)[0]!;
    const [a, b] = [aggregation.points[0]!, aggregation.points[1]!];
    const ab = Math.hypot(b.x - a.x, b.y - a.y);
    expect(diamond.attrs["data-part"]).toBe("end:from");
    expect(diamond.attrs["stroke-width"]).toBe(14);
    expect(diamond.attrs.d).toBe(pathData([a, { x: a.x + ((b.x - a.x) / ab) * 16, y: a.y + ((b.y - a.y) / ab) * 16 }]));
  });

  it("draws edge handles above boxes and notes, so a line end on a box border can be grabbed", () => {
    const edge = model.edges[0]!;
    const content = byClass(renderModel(model, { metrics: DEFAULT_METRICS, selection: new Set([edge.id]) }), "csd-content")[0]!;
    const top = content.children.at(-1)!;
    expect(top.attrs.class).toBe("csd-handles");
    expect(findAll(top, (n) => n.attrs.class === "csd-handle csd-end" && n.attrs["data-id"] === edge.id)).toHaveLength(2);
  });

  it("draws provisional geometry instead of the model's", () => {
    const id = `${NS}IGuiFactory`;
    const moved = renderModel(model, { metrics: DEFAULT_METRICS, provisional: { boxes: new Map([[id, { x: 1, y: 2, width: 3, height: 4 }]]) } });
    const rect = byPart(moved, "box").find((n) => n.attrs["data-id"] === id)!;
    expect([rect.attrs.x, rect.attrs.y, rect.attrs.width, rect.attrs.height]).toEqual(["1", "2", "3", "4"]);
  });

  it("greys out a stale model and applies box colours", () => {
    expect(renderModel(model, { metrics: DEFAULT_METRICS, greyed: true }).attrs.class).toContain("csd-greyed");
    const win = byPart(root, "box").find((n) => n.attrs["data-id"] === `${NS}WinFactory`)!;
    expect(win.attrs.style).toMatch(/^fill:/);
  });
});

describe("toMarkup", () => {
  it("escapes text and attributes and drops undefined attributes", () => {
    expect(toMarkup(h("text", { x: 1, title: 'a"b', skip: undefined }, [], "<A & B>"))).toBe('<text x="1" title="a&quot;b">&lt;A &amp; B&gt;</text>');
  });
});
