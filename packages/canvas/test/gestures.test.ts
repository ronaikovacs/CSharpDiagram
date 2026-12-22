import { describe, expect, it } from "vitest";
import { CORNER_GAP, GestureController, MIN_SIZE } from "../src/gestures";
import { isCorner, simplify } from "../src/routeEditing";
import type { Box, Edge } from "@csd/contract";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const P = (x: number, y: number) => ({ x, y });
const factory = model.boxes.find((b) => b.id === `${NS}IGuiFactory`)!;
const association = model.edges.find((e) => e.id === `association:${NS}Application::_factory`)!;
const bent = model.edges.find((e) => e.points.length >= 4)!;

function drag(target: { id: string; part: string } | undefined, from: { x: number; y: number }, to: { x: number; y: number }, modifiers = {}) {
  const c = new GestureController(model);
  c.down(target, from, modifiers);
  const provisional = c.move(to);
  return { provisional, result: c.up(to) };
}

describe("GestureController", () => {
  it("a tiny drag is a click with its target", () => {
    const { provisional, result } = drag({ id: factory.id, part: "box" }, { x: 10, y: 10 }, { x: 11, y: 11 });
    expect(provisional).toBeUndefined();
    expect(result).toEqual({ kind: "click", target: { id: factory.id, part: "box" }, additive: false });
  });

  it("a double-click on a member edge's role name or multiplicity opens the member popup (T-0077)", () => {
    const at = association.labels[0]!.position;
    for (const part of ["label", "multiplicity"]) {
      expect(drag({ id: association.id, part }, at, at, { double: true }).result).toEqual({ kind: "memberPopup", edge: association });
    }

    expect(drag({ id: association.id, part: "multiplicity" }, at, at).result).toEqual({ kind: "click", target: { id: association.id, part: "multiplicity" }, additive: false });
  });

  it("ctrl-click is additive; a click on the background has no target", () => {
    const c = new GestureController(model);
    c.down(undefined, { x: 0, y: 0 }, { ctrl: true });
    expect(c.up({ x: 0, y: 0 })).toEqual({ kind: "click", target: undefined, additive: true });
  });

  it("moving a box → moveBox, with its edges and notes following", () => {
    const { provisional, result } = drag({ id: factory.id, part: "header" }, { x: 600, y: 50 }, { x: 640, y: 80 });
    expect((result as { edit: { edits: unknown[] } }).edit.edits[0]).toMatchObject({ kind: "moveBox", box: factory.id, x: factory.bounds.x + 40, y: factory.bounds.y + 30 });
    expect(provisional?.boxes?.get(factory.id)).toMatchObject({ x: factory.bounds.x + 40 });
    const attached = model.edges.filter((e) => e.source === factory.id || e.target === factory.id);
    expect([...(provisional?.edges?.keys() ?? [])].sort()).toEqual(attached.map((e) => e.id).sort());
    expect(provisional?.notes?.has(`note:${factory.id}#0`)).toBe(true);
    const note = model.notes.find((n) => n.id === `note:${factory.id}#0`)!;
    expect(provisional?.connectors?.get(note.id)).toEqual(note.connector!.map((p) => ({ x: p.x + 40, y: p.y + 30 })));
  });

  it("dragging a member line moves its box", () => {
    const line = factory.compartments[0]!.lines[0]!;
    expect((drag({ id: line.id, part: "member" }, { x: 0, y: 0 }, { x: 10, y: 0 }).result as { edit: { edits: unknown[] } }).edit.edits[0]).toMatchObject({ kind: "moveBox", box: factory.id });
  });

  it("moving a box keeps drawn routes and sends them with the move (D-94)", () => {
    const drawn = model.edges.filter((e) => e.route !== undefined && (e.source === factory.id || e.target === factory.id) && e.source !== e.target);
    const { result, provisional } = drag({ id: factory.id, part: "header" }, { x: 600, y: 50 }, { x: 640, y: 80 });
    const edits = (result as { edit: { edits: { kind: string; edge?: string; points?: unknown }[] } }).edit.edits;
    expect(edits.slice(1).map((e) => e.edge).sort()).toEqual(drawn.map((e) => e.id).sort());
    for (const e of edits.slice(1)) {
      expect(e.kind).toBe("rerouteEdge");
      expect(e.points).toEqual(provisional?.edges?.get(e.edge!));
    }

    // A box without drawn routes sends a plain moveBox.
    const plain = model.boxes.find((b) => !model.edges.some((e) => e.route !== undefined && (e.source === b.id || e.target === b.id)))!;
    expect(drag({ id: plain.id, part: "header" }, { x: 0, y: 0 }, { x: 30, y: 0 }).result).toMatchObject({ edit: { kind: "moveBox", box: plain.id } });
  });

  it("resizing → resizeBox, never below the minimum size", () => {
    const { result } = drag({ id: factory.id, part: "resize" }, { x: 0, y: 0 }, { x: -1000, y: 20 });
    expect(result).toMatchObject({ edit: { kind: "resizeBox", box: factory.id, width: MIN_SIZE, height: factory.bounds.height + 20 } });
  });

  it("moving a note → moveNote", () => {
    const note = model.notes[0]!;
    expect(drag({ id: note.id, part: "note" }, { x: 0, y: 0 }, { x: 5, y: 7 }).result).toMatchObject({ edit: { kind: "moveNote", note: note.id, x: note.bounds.x + 5, y: note.bounds.y + 7 } });
  });

  it("moving the role name → moveLabel with the text start, whatever the anchor", () => {
    const label = association.labels.find((l) => l.role === "roleName")!;
    for (const anchor of ["start", "middle", "end"] as const) {
      const edges = model.edges.map((e) => (e.id === association.id ? { ...e, labels: e.labels.map((l) => (l === label ? { ...l, anchor } : l)) } : e));
      const c = new GestureController({ ...model, edges }, 3, 6);
      c.down({ id: association.id, part: "label" }, { x: 0, y: 0 });
      c.move({ x: 4, y: -6 });
      const width = label.text.length * 6;
      const start = label.position.x - (anchor === "end" ? width : anchor === "middle" ? width / 2 : 0);
      expect(c.up({ x: 4, y: -6 })).toMatchObject({ edit: { kind: "moveLabel", edge: association.id, x: Math.round(start + 4), y: Math.round(label.position.y - 6) } });
    }
  });

  it("dragging a line end along a side → setAnchor", () => {
    const target = model.boxes.find((b) => b.id === association.target)!;
    const bottom = { x: target.bounds.x + target.bounds.width / 4, y: target.bounds.y + target.bounds.height + 2 };
    const { result, provisional } = drag({ id: association.id, part: "end:to" }, association.points[association.points.length - 1]!, bottom);
    expect(result).toMatchObject({ edit: { kind: "setAnchor", edge: association.id, end: "to", side: "bottom", position: 0.25 } });
    // The engine's anchor point, in whole units (B-0001).
    expect(provisional?.edges?.get(association.id)?.at(-1)).toEqual({ x: Math.round(bottom.x), y: target.bounds.y + target.bounds.height });
  });

  it("a dragged line end snaps to another line end on the same side, and to the middle (D-86)", () => {
    const win = model.edges.find((e) => e.id === `realization:${NS}WinButton->IButton`)!;
    const mac = model.edges.find((e) => e.id === `realization:${NS}MacButton->IButton`)!;
    const target = model.boxes.find((b) => b.id === win.target)!.bounds;
    const other = mac.points.at(-1)!;
    const near = { x: other.x + 4, y: other.y + 1 };
    const joined = drag({ id: win.id, part: "end:to" }, win.points.at(-1)!, near);
    expect(joined.result).toMatchObject({ edit: { kind: "setAnchor", end: "to" } });
    // The ends join on one point (anchor points are whole units, B-0001; this one is also the side's middle).
    expect(joined.provisional?.edges?.get(win.id)?.at(-1)).toEqual(other);

    const middle = { x: target.x + target.width / 2 - 4, y: target.y + target.height };
    expect(drag({ id: win.id, part: "end:to" }, win.points.at(-1)!, middle).result).toMatchObject({ edit: { kind: "setAnchor", position: 0.5 } });

    // Near the corner, away from other ends: kept CORNER_GAP from the corner (D-88).
    const free = { x: target.x + 2, y: target.y + target.height };
    expect(drag({ id: win.id, part: "end:to" }, win.points.at(-1)!, free).result).toMatchObject({ edit: { kind: "setAnchor", position: Math.ceil((CORNER_GAP / target.width) * 1000) / 1000 } });
  });

  it("dragging a last segment sideways snaps its end to another line end (D-86)", () => {
    const win = model.edges.find((e) => e.id === `realization:${NS}WinButton->IButton`)!;
    const mac = model.edges.find((e) => e.id === `realization:${NS}MacButton->IButton`)!;
    const last = win.points.length - 2;
    const [a, b] = [win.points[last]!, win.points[last + 1]!];
    const other = mac.points.at(-1)!;
    expect(a.x).toBe(b.x); // the last segment is vertical, so it slides along x
    const result = drag({ id: win.id, part: `segment:${last}` }, a, { x: a.x + (other.x - b.x) - 4, y: a.y }).result;
    if (result.kind !== "edit" || result.edit.kind !== "rerouteEdge") {
      throw new Error("expected rerouteEdge");
    }

    expect(result.edit.points.at(-1)).toEqual(other);
  });

  it("an end segment dragged past its box and back within one drag (T-0156)", () => {
    const at = association.points[0]!;
    const box = model.boxes.find((b) => b.id === association.source)!.bounds;
    const horizontal = at.y === association.points[1]!.y;
    const far = horizontal ? P(at.x, box.y + box.height + 40) : P(box.x + box.width + 40, at.y);
    const c = new GestureController(model);
    c.down({ id: association.id, part: "segment:0" }, at);
    const shown = c.move(far)!.edges!.get(association.id)!;
    expect(shown[0]).toEqual(horizontal ? P(Math.round(box.x + box.width / 2), box.y + box.height) : P(box.x + box.width, Math.round(box.y + box.height / 2)));
    const near = horizontal ? P(at.x, at.y + 5) : P(at.x + 5, at.y);
    const back = c.move(near)!.edges!.get(association.id)!;
    expect(back.length).toBe(shown.length - 1);
    c.move(far);
    expect(c.up(far)).toMatchObject({ kind: "edit", edit: { kind: "rerouteEdge", edge: association.id, points: shown } });
  });

  it("an end segment past its box: snaps to parallel segments, stops at the other box, and a loop stays on its box (T-0156)", () => {
    const box = (id: string, x: number, y: number) => ({ ...factory, id, bounds: { x, y, width: 100, height: 60 } }) as Box;
    const dragged = (points: Edge["points"], target: string, dy: number, dx = 0, part = "segment:0") => {
      const edge = { ...bent, id: "e", source: "s", target, points } as Edge;
      const c = new GestureController({ ...model, boxes: [box("s", 0, 0), box("t", 300, 100)], notes: [], edges: [edge] });
      c.down({ id: "e", part }, P(110, 30));
      return (c.up(P(110 + dx, 30 + dy)) as { edit: { points: unknown } }).edit.points;
    };
    expect(dragged([P(100, 30), P(150, 30), P(150, 90), P(250, 90), P(250, 130), P(300, 130)], "t", 58)).toEqual([P(50, 60), P(50, 90), P(250, 90), P(250, 130), P(300, 130)]);
    expect(dragged([P(100, 30), P(350, 30), P(350, 100)], "t", 100)).toEqual([P(50, 60), P(50, 130), P(300, 130)]);
    expect(dragged([P(100, 30), P(120, 30), P(120, -20), P(50, -20), P(50, 0)], "s", -50)).toEqual([P(100, 0), P(120, 0), P(120, -20), P(50, -20), P(50, 0)]);
    expect(dragged([P(100, 30), P(120, 30), P(120, -20), P(50, -20), P(50, 0)], "s", 0, -140, "segment:1")).toEqual([P(0, 30), P(-20, 30), P(-20, -20), P(50, -20), P(50, 0)]);
  });

  it("a segment moves as a whole, also with a point on its straight run (T-0156)", () => {
    const line = [P(50, 200), P(50, 180), P(50, 100), P(200, 100), P(200, 60)];
    const edge = { ...bent, id: "e", source: "s", target: "t", points: line } as Edge;
    const box = (id: string, x: number, y: number) => ({ ...factory, id, bounds: { x, y, width: 100, height: 60 } }) as Box;
    for (const part of ["segment:0", "segment:1"]) {
      const c = new GestureController({ ...model, boxes: [box("s", 0, 200), box("t", 150, 0)], notes: [], edges: [edge] });
      c.down({ id: "e", part }, P(50, 150));
      expect(c.up(P(20, 150))).toMatchObject({ edit: { points: [P(20, 200), P(20, 100), P(200, 100), P(200, 60)] } });
      c.down({ id: "e", part }, P(50, 150));
      expect(c.up(P(-60, 150))).toMatchObject({ edit: { points: [P(0, 230), P(-60, 230), P(-60, 100), P(200, 100), P(200, 60)] } });
    }
  });

  it("dragging a segment or a corner → rerouteEdge with an orthogonal polyline", () => {
    for (const target of [{ id: bent.id, part: "segment:2" }, { id: bent.id, part: "corner:1" }]) {
      const { result } = drag(target, bent.points[1]!, { x: bent.points[1]!.x + 15, y: bent.points[1]!.y + 15 });
      expect(result.kind).toBe("edit");
      if (result.kind !== "edit" || result.edit.kind !== "rerouteEdge") {
        throw new Error("expected rerouteEdge");
      }

      const points = result.edit.points;
      expect(points[0]).toEqual(bent.points[0]);
      expect(points.at(-1)).toEqual(bent.points.at(-1));
      for (let i = 0; i + 1 < points.length; i++) {
        expect(points[i]!.x === points[i + 1]!.x || points[i]!.y === points[i + 1]!.y).toBe(true);
      }
    }
  });

  it("a dragged middle segment snaps onto a parallel segment, so they collapse (D-93)", () => {
    // A loop: right, up, right, down, left, down. Segment 3 (x = 300) dragged to x = 255 snaps onto segment 1 (x = 250).
    const loop = { ...bent, points: [P(200, 100), P(250, 100), P(250, 20), P(300, 20), P(300, 140), P(240, 140), P(240, 200)] };
    const c = new GestureController({ ...model, edges: [loop] });
    c.down({ id: loop.id, part: "segment:3" }, P(300, 80));
    c.move(P(255, 80));
    const result = c.up(P(255, 80));
    expect(result).toMatchObject({ kind: "edit", edit: { kind: "rerouteEdge" } });
    const points = (result as { edit: { points: { x: number; y: number }[] } }).edit.points;
    expect(points).toEqual(simplify([P(200, 100), P(250, 100), P(250, 20), P(250, 20), P(250, 140), P(240, 140), P(240, 200)]));
    expect(points.filter((p) => p.x === 255)).toHaveLength(0);
  });

  it("alt-drag on a segment inserts a step", () => {
    const a = bent.points[1]!;
    const b = bent.points[2]!;
    const mid = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
    const { result } = drag({ id: bent.id, part: "segment:1" }, mid, { x: mid.x + 20, y: mid.y + 20 }, { alt: true });
    expect(result.kind === "edit" && result.edit.kind === "rerouteEdge" && result.edit.points.length).toBe(simplify(bent.points).length + 2);
  });

  it("double-click on a corner straightens it at once", () => {
    const c = new GestureController(model);
    const corner = bent.points.findIndex((_, i) => isCorner(bent.points, i));
    const result = c.down({ id: bent.id, part: `corner:${corner}` }, bent.points[corner]!, { double: true });
    expect(result).toMatchObject({ kind: "edit", edit: { kind: "rerouteEdge", edge: bent.id } });
    expect(c.active).toBe(false);
  });

  describe("double-click on a line (D-97)", () => {
    // A (0..100, 200..300) and B (300..400, 250..400) overlap vertically in 250..300.
    const boxA: Box = { ...factory, id: "A", bounds: { x: 0, y: 200, width: 100, height: 100 } };
    const boxB: Box = { ...factory, id: "B", bounds: { x: 300, y: 250, width: 100, height: 150 } };
    const line = (points: { x: number; y: number }[], route = true): Edge => {
      const { route: _drop, ...rest } = association;
      return { ...rest, id: "e", source: "A", target: "B", points, ...(route ? { route: [10] } : {}) };
    };

    const dbl = (edge: Edge, boxes: Box[] = [boxA, boxB]) => {
      const c = new GestureController({ ...model, boxes, edges: [edge], notes: [] });
      const at = { x: (edge.points[1]!.x + edge.points[2]!.x) / 2, y: (edge.points[1]!.y + edge.points[2]!.y) / 2 };
      c.down({ id: "e", part: "segment:1" }, at, { double: true });
      return c.up(at);
    };
    const z = line([P(100, 220), P(200, 220), P(200, 380), P(300, 380)]);

    it("a double-clicked line between overlapping boxes becomes straight, clear of the corners", () => {
      // The start (220) lies above the overlap 250..300, so the line goes 12 units below its top.
      expect(dbl(z)).toMatchObject({ kind: "edit", edit: { kind: "rerouteEdge", edge: "e", points: [P(100, 250 + CORNER_GAP), P(300, 250 + CORNER_GAP)] } });
      const inside = line([P(100, 270), P(200, 270), P(200, 380), P(300, 380)]);
      expect(dbl(inside)).toMatchObject({ edit: { points: [P(100, 270), P(300, 270)] } });
    });

    it("without overlap, or with a box in the way, a double-click resets the route and fixed ends", () => {
      const fixed = { ...z, from: { ...z.from, fixed: true }, to: { ...z.to, fixed: true } };
      const apart: Box = { ...boxB, bounds: { x: 300, y: 330, width: 100, height: 150 } };
      expect(dbl(fixed, [boxA, apart])).toMatchObject({
        kind: "edit",
        edit: { kind: "batch", edits: [{ kind: "resetRoute", edge: "e" }, { kind: "resetAnchor", end: "from" }, { kind: "resetAnchor", end: "to" }] },
      });
      const blocker: Box = { ...factory, id: "C", bounds: { x: 180, y: 240, width: 40, height: 80 } };
      expect(dbl({ ...z, from: { ...z.from, fixed: false }, to: { ...z.to, fixed: false } }, [boxA, boxB, blocker])).toMatchObject({ edit: { kind: "resetRoute", edge: "e" } });
    });

    it("an already straight line, or an automatic line with nothing fixed, gives no edit", () => {
      const straight = line([P(100, 270), P(150, 270), P(200, 270), P(300, 270)]);
      expect(dbl(straight)).toEqual({ kind: "none" });
      const apart: Box = { ...boxB, bounds: { x: 300, y: 330, width: 100, height: 150 } };
      const free = { ...line([P(100, 220), P(200, 220), P(200, 380), P(300, 380)], false), from: { ...z.from, fixed: false }, to: { ...z.to, fixed: false } };
      expect(dbl(free, [boxA, apart])).toEqual({ kind: "none" });
    });

    it("moving a box no longer straightens a line (D-94 only)", () => {
      const c = new GestureController({ ...model, boxes: [boxA, boxB], edges: [z], notes: [] });
      c.down({ id: "B", part: "header" }, P(350, 260));
      c.move(P(360, 160));
      const edits = (c.up(P(360, 160)) as { edit: { edits: { points: unknown[] }[] } }).edit.edits;
      expect(edits[1]!.points.length).toBeGreaterThan(2);
    });
  });

  it("a dragged corner or segment snaps onto a line sharing its start or end box (D-98)", () => {
    const sibling = { ...bent, id: "sib", points: [P(0, 0), P(0, 150), P(500, 150)] };
    const other = { ...bent, id: "other", source: "X", target: "Y", points: [P(0, 0), P(0, 120), P(500, 120)] };
    const mine = { ...bent, points: [P(200, 100), P(260, 100), P(260, 200), P(240, 200), P(240, 300)] };
    const c = new GestureController({ ...model, edges: [mine, sibling, other] });
    c.down({ id: mine.id, part: "segment:2" }, P(250, 200));
    c.move(P(250, 155));
    const points = (c.up(P(250, 155)) as { edit: { points: { x: number; y: number }[] } }).edit.points;
    expect(points.some((p) => p.y === 150)).toBe(true);

    const d = new GestureController({ ...model, edges: [mine, other] });
    d.down({ id: mine.id, part: "segment:2" }, P(250, 200));
    d.move(P(250, 125));
    expect((d.up(P(250, 125)) as { edit: { points: { x: number; y: number }[] } }).edit.points.some((p) => p.y === 125)).toBe(true);

    // A line whose start is this line's end does not count.
    const chained = { ...bent, id: "chained", source: bent.target, target: "Z", points: [P(0, 0), P(0, 150), P(500, 150)] };
    const e = new GestureController({ ...model, edges: [mine, chained] });
    e.down({ id: mine.id, part: "segment:2" }, P(250, 200));
    e.move(P(250, 155));
    expect((e.up(P(250, 155)) as { edit: { points: { x: number; y: number }[] } }).edit.points.some((p) => p.y === 155)).toBe(true);

    // A dragged corner snaps on both axes.
    const f = new GestureController({ ...model, edges: [mine, sibling, { ...sibling, id: "sib2", points: [P(0, 0), P(253, 0), P(253, 500)] }] });
    f.down({ id: mine.id, part: "corner:2" }, P(260, 200));
    f.move(P(257, 154));
    const cornered = (f.up(P(257, 154)) as { edit: { points: { x: number; y: number }[] } }).edit.points;
    expect(cornered).toContainEqual(P(253, 150));
  });
});
