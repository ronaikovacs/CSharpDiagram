// Pointer gestures on hit targets (D-47) → provisional geometry while dragging (5.3, D-48) and one CanvasEdit at the end.
// Pure: points are diagram coordinates; the canvas feeds it from DOM events.
import type { Box, CanvasEdit, DiagramModel, Edge, Point, Rect } from "@csd/contract";
import { boxAt } from "./connect.js";
import { markerLength, type Provisional } from "./render.js";
import { type RouteEnds, followBox, insertStep, isCorner, moveCorner, moveSegment, simplePath, simplify, slideOnBox, snapOnSide, straightBetween, straightenCorner } from "./routeEditing.js";

export interface HitTarget {
  id: string;
  /** `box`, `header`, `member`, `resize`, `connect`, `add:<compartment>`, `segment:<i>`, `corner:<i>`, `end:from`, `end:to`, `label`, `multiplicity`, `note`. */
  part: string;
}

export interface Modifiers {
  alt?: boolean;
  shift?: boolean;
  ctrl?: boolean;
  /** Second click of a double-click. */
  double?: boolean;
}

export type GestureResult =
  | { kind: "none" }
  | { kind: "click"; target: HitTarget | undefined; additive: boolean }
  /** T-0077: a double-click on a member edge's role name or multiplicity opens the member popup. */
  | { kind: "memberPopup"; edge: Edge }
  /** T-0088: a line drawn from a box's connector handle and dropped on a box (the same one included). */
  | { kind: "connect"; source: string; target: string }
  | { kind: "edit"; edit: CanvasEdit; provisional: Provisional };

/** Smallest box size a resize can produce, in diagram units. */
export const MIN_SIZE = 20;

/** D-94: how far past the end's marker a step goes when a moved box adds one to a drawn route. */
export const STEP_GAP = 10;

/** D-88: a dragged line end stays this far (diagram units, the router's margin) from box corners. */
export const CORNER_GAP = 12;

type Drag =
  | { kind: "moveBox"; box: Box }
  | { kind: "resize"; box: Box }
  | { kind: "moveNote"; id: string; bounds: Rect }
  | { kind: "label"; edge: Edge; position: Point; start: Point }
  | { kind: "end"; edge: Edge; end: "from" | "to" }
  | { kind: "segment"; edge: Edge; index: number; step: boolean }
  | { kind: "corner"; edge: Edge; index: number }
  | { kind: "select" }
  | { kind: "connect"; box: Box; from: Point };

export class GestureController {
  private drag: Drag | undefined;
  private target: HitTarget | undefined;
  private start: Point = { x: 0, y: 0 };
  private modifiers: Modifiers = {};
  private moved = false;

  /**
   * @param model The model on screen.
   * @param clickTolerance Diagram units below which a drag is a click (D-50: 3 screen pixels / zoom).
   */
  /** `charWidth` turns a label's drawn anchor into its text start for `moveLabel`. */
  constructor(
    private readonly model: DiagramModel,
    private readonly clickTolerance = 3,
    private readonly charWidth = 6,
  ) {}

  private ends(edge: Edge): RouteEnds {
    const from = this.model.boxes.find((b) => b.id === edge.source)?.bounds;
    const to = this.model.boxes.find((b) => b.id === edge.target)?.bounds;
    return { ...(from !== undefined ? { from } : {}), ...(to !== undefined ? { to } : {}) };
  }

  /** The ends of the other edges at `box` (D-86: line ends snap to them). */
  private otherEnds(box: string, except: string): Point[] {
    return this.model.edges
      .filter((e) => e.id !== except && e.points.length > 0)
      .flatMap((e) => [...(e.source === box ? [e.points[0]!] : []), ...(e.target === box ? [e.points[e.points.length - 1]!] : [])]);
  }

  /** D-86: how far a line end snaps, in diagram units (twice the click tolerance). */
  private get snapTolerance(): number {
    return 2 * this.clickTolerance;
  }

  get active(): boolean {
    return this.drag !== undefined;
  }

  down(target: HitTarget | undefined, point: Point, modifiers: Modifiers = {}): GestureResult {
    this.target = target;
    this.start = point;
    this.modifiers = modifiers;
    this.moved = false;
    this.drag = target === undefined ? { kind: "select" } : this.dragFor(target, modifiers);

    // Double-click on a corner straightens it at once.
    if (modifiers.double && this.drag?.kind === "corner") {
      const { edge, index } = this.drag;
      this.drag = undefined;
      const line = simplify(edge.points);
      const at = line.findIndex((p) => p.x === edge.points[index]!.x && p.y === edge.points[index]!.y);
      return at > 0 ? this.reroute(edge, straightenCorner(line, at, this.ends(edge))) : { kind: "none" };
    }

    return { kind: "none" };
  }

  /** Provisional geometry for the drag so far, or undefined while it is still a click. */
  move(point: Point): Provisional | undefined {
    if (this.drag === undefined) {
      return undefined;
    }

    // Whole diagram units: the edits are written into the .csd text.
    const delta = { x: Math.round(point.x - this.start.x), y: Math.round(point.y - this.start.y) };
    if (!this.moved && Math.hypot(delta.x, delta.y) < this.clickTolerance) {
      return undefined;
    }

    this.moved = true;
    if (this.drag.kind === "connect") {
      return { link: { from: this.drag.from, to: point, over: boxAt(this.model, point)?.id } };
    }

    return this.outcome(point, delta)?.provisional;
  }

  up(point: Point): GestureResult {
    const drag = this.drag;
    this.drag = undefined;
    if (drag === undefined) {
      return { kind: "none" };
    }

    // Whole diagram units: the edits are written into the .csd text.
    const delta = { x: Math.round(point.x - this.start.x), y: Math.round(point.y - this.start.y) };
    if (drag.kind === "connect") {
      // Dropping on empty canvas (or not dragging at all) does nothing.
      const target = this.moved ? boxAt(this.model, point) : undefined;
      return target === undefined ? { kind: "none" } : { kind: "connect", source: drag.box.id, target: target.id };
    }

    if (!this.moved && Math.hypot(delta.x, delta.y) < this.clickTolerance) {
      if (drag.kind === "segment" && this.modifiers.double && !this.modifiers.alt) {
        return this.straightenOrReset(drag.edge);
      }

      const part = this.target?.part;
      if (this.modifiers.double && (part === "label" || part === "multiplicity")) {
        const edge = this.model.edges.find((e) => e.id === this.target?.id);
        if (edge?.member !== undefined) {
          return { kind: "memberPopup", edge };
        }
      }

      return { kind: "click", target: this.target, additive: Boolean(this.modifiers.ctrl || this.modifiers.shift) };
    }

    this.drag = drag;
    const outcome = this.outcome(point, delta);
    this.drag = undefined;
    return outcome === undefined ? { kind: "none" } : { kind: "edit", ...outcome };
  }

  cancel(): void {
    this.drag = undefined;
  }

  private dragFor(target: HitTarget, modifiers: Modifiers): Drag | undefined {
    const { id, part } = target;
    const box = this.model.boxes.find((b) => b.id === id);
    const edge = this.model.edges.find((e) => e.id === id);
    const note = this.model.notes.find((n) => n.id === id);
    if ((part === "box" || part === "header") && box !== undefined) {
      return { kind: "moveBox", box };
    }

    if (part === "member") {
      // Dragging a member line moves its box.
      const owner = this.model.boxes.find((b) => b.compartments.some((c) => c.lines.some((l) => l.id === id)));
      return owner === undefined ? undefined : { kind: "moveBox", box: owner };
    }

    if (part === "connect" && box !== undefined) {
      return { kind: "connect", box, from: this.start };
    }

    if (part === "resize" && box !== undefined) {
      return { kind: "resize", box };
    }

    if (part === "note" && note !== undefined) {
      return { kind: "moveNote", id, bounds: note.bounds };
    }

    if (edge === undefined) {
      return undefined;
    }

    if (part === "label") {
      const label = edge.labels.find((l) => l.role === "roleName");
      if (label === undefined) {
        return undefined;
      }

      // moveLabel takes the text start; the drawn position is where `anchor` puts the text (end / middle / start).
      const width = label.text.length * this.charWidth;
      const shift = label.anchor === "end" ? width : label.anchor === "middle" ? width / 2 : 0;
      return { kind: "label", edge, position: label.position, start: { x: label.position.x - shift, y: label.position.y } };
    }

    if (part === "end:from" || part === "end:to") {
      return { kind: "end", edge, end: part === "end:from" ? "from" : "to" };
    }

    if (part === "multiplicity") {
      // Not draggable; a double-click opens the member popup (T-0077).
      return { kind: "select" };
    }

    const [name, index] = part.split(":");
    if (name === "segment") {
      return { kind: "segment", edge, index: Number(index), step: Boolean(modifiers.alt || modifiers.double) };
    }

    if (name === "corner") {
      return { kind: "corner", edge, index: Number(index) };
    }

    return undefined;
  }

  private outcome(point: Point, delta: Point): { edit: CanvasEdit; provisional: Provisional } | undefined {
    const drag = this.drag;
    switch (drag?.kind) {
      case "moveBox": {
        const b = drag.box.bounds;
        const bounds = { ...b, x: b.x + delta.x, y: b.y + delta.y };
        const provisional = this.boxFeedback(drag.box, bounds, delta);
        const move: CanvasEdit = { kind: "moveBox", box: drag.box.id, x: bounds.x, y: bounds.y };
        // D-94: lines with a drawn route keep it, adapted near the box; one undo step.
        const unmoved = delta.x === 0 && delta.y === 0;
        const reroutes = [...(unmoved ? [] : provisional.adapted)].map((id): CanvasEdit => ({ kind: "rerouteEdge", edge: id, points: [...provisional.edges!.get(id)!] }));
        return { edit: reroutes.length === 0 ? move : { kind: "batch", edits: [move, ...reroutes] }, provisional };
      }
      case "resize": {
        const b = drag.box.bounds;
        const bounds = { ...b, width: Math.max(MIN_SIZE, b.width + delta.x), height: Math.max(MIN_SIZE, b.height + delta.y) };
        return { edit: { kind: "resizeBox", box: drag.box.id, width: bounds.width, height: bounds.height }, provisional: { boxes: new Map([[drag.box.id, bounds]]) } };
      }
      case "moveNote": {
        const bounds = { ...drag.bounds, x: drag.bounds.x + delta.x, y: drag.bounds.y + delta.y };
        return { edit: { kind: "moveNote", note: drag.id, x: bounds.x, y: bounds.y }, provisional: { notes: new Map([[drag.id, bounds]]) } };
      }
      case "label": {
        const position = { x: drag.position.x + delta.x, y: drag.position.y + delta.y };
        return {
          edit: { kind: "moveLabel", edge: drag.edge.id, x: Math.round(drag.start.x + delta.x), y: Math.round(drag.start.y + delta.y) },
          provisional: { labels: new Map([[drag.edge.id, position]]) },
        };
      }
      case "end": {
        const box = this.model.boxes.find((b) => b.id === (drag.end === "from" ? drag.edge.source : drag.edge.target));
        if (box === undefined) {
          return undefined;
        }

        const slid = snapOnSide(box.bounds, slideOnBox(box.bounds, point, CORNER_GAP), this.otherEnds(box.id, drag.edge.id), this.snapTolerance, CORNER_GAP);
        const points = drag.end === "from" ? [slid.point, ...drag.edge.points.slice(1)] : [...drag.edge.points.slice(0, -1), slid.point];
        const from = points[0]!;
        const to = points[points.length - 1]!;
        const feedback = drag.end === "from" ? simplePath(from, slid.side, to) : simplePath(from, drag.edge.from.side, to);
        return {
          edit: { kind: "setAnchor", edge: drag.edge.id, end: drag.end, side: slid.side, position: slid.position },
          provisional: { edges: new Map([[drag.edge.id, feedback]]) },
        };
      }
      case "segment": {
        const { edge, index } = drag;
        const points = drag.step ? insertStep(edge.points, index, this.start, delta) : this.snapEnds(edge, index, delta);
        return this.rerouteOutcome(edge, points);
      }
      case "corner": {
        // Corners are found on the simplified line; a point on a straight run (the end of a Draw path) starts a step.
        const { edge, index } = drag;
        const corner = edge.points[index]!;
        const to = { x: this.snapLine(edge, false, corner.x + delta.x) ?? corner.x + delta.x, y: this.snapLine(edge, true, corner.y + delta.y) ?? corner.y + delta.y };
        const line = simplify(edge.points);
        const at = line.findIndex((p) => p.x === corner.x && p.y === corner.y);
        return this.rerouteOutcome(edge, at > 0 && isCorner(line, at) ? moveCorner(line, at, to) : insertStep(edge.points, index, corner, delta));
      }
      default:
        return undefined;
    }
  }

  /**
   * D-97: a double-clicked line between boxes that overlap across it (and with nothing in the way) becomes straight, at
   * its start's height (or x) where possible; any other line goes back to automatic routing.
   */
  private straightenOrReset(edge: Edge): GestureResult {
    const ends = this.ends(edge);
    const start = edge.points[0];
    if (ends.from !== undefined && ends.to !== undefined && start !== undefined && edge.source !== edge.target) {
      const line = straightBetween(ends.from, ends.to, { x: Math.round(start.x), y: Math.round(start.y) }, CORNER_GAP, this.obstacles(edge.source, edge.target));
      if (line !== undefined) {
        const now = simplify(edge.points);
        const same = now.length === 2 && line.every((p, i) => Math.abs(p.x - now[i]!.x) < 0.5 && Math.abs(p.y - now[i]!.y) < 0.5);
        return same ? { kind: "none" } : this.reroute(edge, line);
      }
    }

    const resets: CanvasEdit[] = [
      ...(edge.route !== undefined ? [{ kind: "resetRoute", edge: edge.id } as const] : []),
      ...(edge.from.fixed ? [{ kind: "resetAnchor", edge: edge.id, end: "from" } as const] : []),
      ...(edge.to.fixed ? [{ kind: "resetAnchor", edge: edge.id, end: "to" } as const] : []),
    ];
    return resets.length === 0 ? { kind: "none" } : { kind: "edit", edit: resets.length === 1 ? resets[0]! : { kind: "batch", edits: resets }, provisional: {} };
  }

  /** Every box's bounds except the two given (the line's own boxes). */
  private obstacles(...except: string[]): Rect[] {
    return this.model.boxes.filter((b) => !except.includes(b.id)).map((b) => b.bounds);
  }

  /**
   * D-98: the nearest horizontal (or vertical) line within the snap tolerance of `moved` among the segments of the lines
   * sharing `edge`'s start or end box (start with start, end with end), or undefined.
   */
  private snapLine(edge: Edge, horizontal: boolean, moved: number): number | undefined {
    let best: number | undefined;
    for (const e of this.model.edges) {
      if (e.id === edge.id || (e.source !== edge.source && e.target !== edge.target)) {
        continue;
      }

      for (let j = 0; j + 1 < e.points.length; j++) {
        const [p, q] = [e.points[j]!, e.points[j + 1]!];
        if ((horizontal ? p.y !== q.y : p.x !== q.x) || (p.x === q.x && p.y === q.y)) {
          continue;
        }

        const line = horizontal ? p.y : p.x;
        if (Math.abs(line - moved) <= this.snapTolerance && (best === undefined || Math.abs(line - moved) < Math.abs(best - moved))) {
          best = line;
        }
      }
    }

    return best;
  }

  /**
   * D-93: a dragged middle segment snaps onto the line of another parallel segment of the same route within the snap
   * tolerance, so the two collapse into one exactly; failing that, onto a segment of a line sharing an end box (D-98).
   */
  private collapse(edge: Edge, index: number, delta: Point): Point {
    const a = edge.points[index];
    const b = edge.points[index + 1];
    if (a === undefined || b === undefined || index === 0 || index + 1 === edge.points.length - 1) {
      return delta;
    }

    const horizontal = a.y === b.y;
    const moved = horizontal ? a.y + delta.y : a.x + delta.x;
    let best: number | undefined;
    for (let j = 0; j + 1 < edge.points.length; j++) {
      const [p, q] = [edge.points[j]!, edge.points[j + 1]!];
      if (j === index || (horizontal ? p.y !== q.y : p.x !== q.x) || (p.x === q.x && p.y === q.y)) {
        continue;
      }

      const line = horizontal ? p.y : p.x;
      if (Math.abs(line - moved) <= this.snapTolerance && (best === undefined || Math.abs(line - moved) < Math.abs(best - moved))) {
        best = line;
      }
    }

    best ??= this.snapLine(edge, horizontal, moved);
    return best === undefined ? delta : horizontal ? { x: delta.x, y: best - a.y } : { x: best - a.x, y: delta.y };
  }

  /** Moves segment `index`; a first or last segment's end snaps along its box side (D-86), a middle one onto parallel ones (D-93). */
  private snapEnds(edge: Edge, index: number, dragged: Point): Point[] {
    const delta = this.collapse(edge, index, dragged);
    const ends = this.ends(edge);
    const moved = moveSegment(edge.points, index, delta, ends);
    const last = index + 1 === edge.points.length - 1;
    for (const [isEnd, box, id, at] of [
      [index === 0, ends.from, edge.source, 0],
      [last, ends.to, edge.target, moved.length - 1],
    ] as const) {
      const end = moved[at];
      if (!isEnd || box === undefined || end === undefined) {
        continue;
      }

      const slid = slideOnBox(box, end);
      const snapped = snapOnSide(box, slid, this.otherEnds(id, edge.id), this.snapTolerance);
      if (snapped !== slid) {
        // Measured from the real end: the slid point's position is rounded.
        const shift = slid.side === "top" || slid.side === "bottom" ? { x: snapped.point.x - end.x, y: 0 } : { x: 0, y: snapped.point.y - end.y };
        return moveSegment(edge.points, index, { x: delta.x + shift.x, y: delta.y + shift.y }, ends);
      }
    }

    return moved;
  }

  private reroute(edge: Edge, points: Point[]): GestureResult {
    return { kind: "edit", ...this.rerouteOutcome(edge, points) };
  }

  private rerouteOutcome(edge: Edge, points: Point[]): { edit: CanvasEdit; provisional: Provisional } {
    const route = simplify(points);
    return { edit: { kind: "rerouteEdge", edge: edge.id, points: route }, provisional: { edges: new Map([[edge.id, route]]) } };
  }

  /** D-48: the moved box, its notes, and its edges as simple paths between the moved anchors. */
  private boxFeedback(box: Box, bounds: Rect, delta: Point): Provisional & { adapted: Set<string> } {
    const edges = new Map<string, Point[]>();
    const adapted = new Set<string>();
    for (const edge of this.model.edges) {
      const fromMoves = edge.source === box.id;
      const toMoves = edge.target === box.id;
      if (!fromMoves && !toMoves) {
        continue;
      }

      const first = edge.points[0]!;
      const last = edge.points[edge.points.length - 1]!;
      const from = fromMoves ? { x: first.x + delta.x, y: first.y + delta.y } : first;
      const to = toMoves ? { x: last.x + delta.x, y: last.y + delta.y } : last;
      if (fromMoves && toMoves) {
        edges.set(edge.id, edge.points.map((p) => ({ x: p.x + delta.x, y: p.y + delta.y })));
      } else if (edge.route !== undefined) {
        // Every box but the moved one; the line's other end box counts too (its border alone never counts).
        edges.set(edge.id, followBox(edge.points, fromMoves, delta, this.obstacles(box.id), markerLength(edge.kind, fromMoves ? "from" : "to") + STEP_GAP));
        adapted.add(edge.id);
      } else {
        edges.set(edge.id, simplePath(from, edge.from.side, to));
      }
    }

    const memberIds = new Set(box.compartments.flatMap((c) => c.lines.map((l) => l.id)));
    const notes = new Map<string, Rect>();
    const connectors = new Map<string, Point[]>();
    for (const note of this.model.notes) {
      if (note.owner === box.id || memberIds.has(note.owner)) {
        notes.set(note.id, { ...note.bounds, x: note.bounds.x + delta.x, y: note.bounds.y + delta.y });
        // The note and its owner move together, so the whole line moves with them.
        if (note.connector !== undefined) {
          connectors.set(note.id, note.connector.map((p) => ({ x: p.x + delta.x, y: p.y + delta.y })));
        }
      }
    }

    return { boxes: new Map([[box.id, bounds]]), edges, notes, connectors, adapted };
  }
}
