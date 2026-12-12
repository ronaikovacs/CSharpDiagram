import { describe, expect, it } from "vitest";
import type { CanvasEdit, Rect } from "@csd/contract";
import { GestureController } from "../src/gestures";
import { abstractFactory, NS } from "./fixture";

// T-0107: a drag on the background selects with a rectangle; dragging a selected box moves the whole selection.
const model = abstractFactory();
const box = (name: string) => model.boxes.find((b) => b.id === `${NS}${name}`)!;
const around = (...rects: Rect[]) => {
  const x = Math.min(...rects.map((r) => r.x)) - 5;
  const y = Math.min(...rects.map((r) => r.y)) - 5;
  return { from: { x, y }, to: { x: Math.max(...rects.map((r) => r.x + r.width)) + 5, y: Math.max(...rects.map((r) => r.y + r.height)) + 5 } };
};

describe("selection rectangle (T-0107)", () => {
  it("selects the boxes wholly inside, and shows the rectangle while dragging", () => {
    const win = box("WinFactory");
    const mac = box("MacFactory");
    const { from, to } = around(win.bounds, mac.bounds);
    const c = new GestureController(model);
    c.down(undefined, from);
    expect(c.move(to)?.marquee).toEqual({ x: from.x, y: from.y, width: to.x - from.x, height: to.y - from.y });
    const result = c.up(to);
    expect(result.kind).toBe("marquee");
    const ids = result.kind === "marquee" ? result.ids : [];
    expect(ids).toContain(win.id);
    expect(ids).toContain(mac.id);
    // Only wholly inside: every selected box lies in the rectangle.
    for (const id of ids) {
      const r = model.boxes.find((b) => b.id === id)?.bounds ?? model.notes.find((n) => n.id === id)!.bounds;
      expect(r.x >= from.x && r.y >= from.y && r.x + r.width <= to.x && r.y + r.height <= to.y).toBe(true);
    }
  });

  it("selects notes too, adds with Ctrl, and a drag that starts dragging nothing selects nothing", () => {
    const note = model.notes[0]!;
    const { from, to } = around(note.bounds);
    const c = new GestureController(model);
    c.down(undefined, from, { ctrl: true });
    c.move(to);
    expect(c.up(to)).toEqual({ kind: "marquee", ids: [note.id], additive: true });

    const empty = new GestureController(model);
    empty.down(undefined, { x: -500, y: -500 });
    empty.move({ x: -400, y: -400 });
    expect(empty.up({ x: -400, y: -400 })).toEqual({ kind: "marquee", ids: [], additive: false });
  });

  it("is cancelled without a result", () => {
    const c = new GestureController(model);
    c.down(undefined, { x: 0, y: 0 });
    c.move({ x: 100, y: 100 });
    c.cancel();
    expect(c.up({ x: 100, y: 100 })).toEqual({ kind: "none" });
  });
});

describe("moving the selection (T-0107)", () => {
  const win = box("WinFactory");
  const mac = box("MacFactory");
  const factory = box("IGuiFactory");

  function dragSelected(selection: string[], target: string, dx: number, dy: number) {
    const c = new GestureController(model, 3, 6, new Set(selection));
    const at = { x: model.boxes.find((b) => b.id === target)!.bounds.x + 5, y: model.boxes.find((b) => b.id === target)!.bounds.y + 5 };
    c.down({ id: target, part: "header" }, at);
    const provisional = c.move({ x: at.x + dx, y: at.y + dy });
    return { provisional, result: c.up({ x: at.x + dx, y: at.y + dy }) };
  }

  it("moves every selected box in one batch (one undo step)", () => {
    const { provisional, result } = dragSelected([win.id, mac.id], win.id, 40, 20);
    expect(result.kind).toBe("edit");
    const edit = result.kind === "edit" ? result.edit : undefined;
    expect(edit?.kind).toBe("batch");
    const edits = edit?.kind === "batch" ? edit.edits : [];
    const moves = edits.filter((e): e is Extract<CanvasEdit, { kind: "moveBox" }> => e.kind === "moveBox");
    expect(moves).toEqual([
      { kind: "moveBox", box: win.id, x: win.bounds.x + 40, y: win.bounds.y + 20 },
      { kind: "moveBox", box: mac.id, x: mac.bounds.x + 40, y: mac.bounds.y + 20 },
    ]);
    expect(provisional?.boxes?.get(mac.id)).toEqual({ ...mac.bounds, x: mac.bounds.x + 40, y: mac.bounds.y + 20 });
  });

  it("shifts lines between moved boxes as a whole and leaves their routes to the engine", () => {
    const { provisional, result } = dragSelected([win.id, mac.id, factory.id], factory.id, 30, 0);
    const inside = model.edges.filter((e) => [win.id, mac.id, factory.id].includes(e.source) && [win.id, mac.id, factory.id].includes(e.target));
    expect(inside.length).toBeGreaterThan(0);
    for (const e of inside) {
      expect(provisional?.edges?.get(e.id)).toEqual(e.points.map((p) => ({ x: p.x + 30, y: p.y })));
    }

    const edits = result.kind === "edit" && result.edit.kind === "batch" ? result.edit.edits : [];
    expect(edits.some((e) => e.kind === "rerouteEdge" && inside.some((i) => i.id === e.edge))).toBe(false);
  });

  it("moves a box alone when it is not selected, or is the only thing selected", () => {
    // A single box may come with reroutes of its drawn lines (D-94), but no other box moves.
    const movedBoxes = (selection: string[]) => {
      const { result } = dragSelected(selection, win.id, 10, 0);
      const edit = result.kind === "edit" ? result.edit : undefined;
      const edits = edit === undefined ? [] : edit.kind === "batch" ? edit.edits : [edit];
      return edits.flatMap((e) => (e.kind === "moveBox" ? [e.box] : []));
    };
    expect(movedBoxes([mac.id])).toEqual([win.id]);
    expect(movedBoxes([win.id])).toEqual([win.id]);
  });

  it("moves selected notes with the boxes, but not a note whose box moves too", () => {
    const ownerOf = (owner: string) => model.boxes.find((b) => b.id === owner || b.compartments.some((c) => c.lines.some((l) => l.id === owner)));
    const owned = model.notes.find((n) => ownerOf(n.owner) !== undefined && ownerOf(n.owner)!.id !== win.id)!;
    const box = ownerOf(owned.owner)!;
    const edits = (selection: string[], target: string) => {
      const { result } = dragSelected(selection, target, 10, 10);
      return result.kind === "edit" && result.edit.kind === "batch" ? result.edit.edits : [];
    };

    // Its box moves too: the note follows by itself (its position is relative to the box).
    expect(edits([box.id, win.id, owned.id], win.id).some((e) => e.kind === "moveNote")).toBe(false);
    // Its box stays: the note gets its own move.
    expect(edits([win.id, owned.id], win.id)).toContainEqual({ kind: "moveNote", note: owned.id, x: owned.bounds.x + 10, y: owned.bounds.y + 10 });
  });
});
