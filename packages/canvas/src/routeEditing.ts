// Orthogonal polyline operations of app-decisions "Route editing". All keep the polyline orthogonal and its two ends where
// they are (on the boxes); the engine turns the result into canonical From / Draw / To (csd-syntax 4.7).
import type { Point, Rect, Side } from "@csd/contract";

const EPS = 1e-6;

const same = (a: number, b: number) => Math.abs(a - b) < EPS;

export function isHorizontal(a: Point, b: Point): boolean {
  return same(a.y, b.y) && !same(a.x, b.x);
}

/** True if `p` lies on the orthogonal segment a → b. */
export function onSegment(p: Point, a: Point, b: Point): boolean {
  return p.x >= Math.min(a.x, b.x) - EPS && p.x <= Math.max(a.x, b.x) + EPS && p.y >= Math.min(a.y, b.y) - EPS && p.y <= Math.max(a.y, b.y) + EPS;
}

/** Drops repeated points and points in the middle of a straight run (also where a run turns back on itself). */
export function simplify(points: readonly Point[]): Point[] {
  const out: Point[] = [];
  for (const p of points) {
    out.push({ ...p });
    for (;;) {
      const n = out.length;
      const [a, b, c] = [out[n - 3], out[n - 2], out[n - 1]];
      if (b !== undefined && c !== undefined && same(b.x, c.x) && same(b.y, c.y)) {
        out.splice(n - 2, 1);
      } else if (a !== undefined && b !== undefined && c !== undefined && ((same(a.x, b.x) && same(b.x, c.x)) || (same(a.y, b.y) && same(b.y, c.y)))) {
        out.splice(n - 2, 1);
      } else {
        break;
      }
    }
  }

  return out;
}

/** The boxes at the two ends of a route, so an end segment can slide its end along the box side. */
export interface RouteEnds {
  from?: Rect;
  to?: Rect;
}

/** T-0156: how far past the edge of the box at each end a dragged end segment must be to get a segment that joins it to the box. */
export interface PastGaps {
  from: number;
  to: number;
}

/**
 * Drag segment `i` (points[i] → points[i+1]) sideways by `delta`. A middle segment's moved copy is joined to the old
 * points by steps across; where a neighbouring segment runs across anyway, `simplify` merges the step into it, so
 * neighbours stretch. A first or last segment slides its end along the box side instead (a new anchor), clamped to the
 * side when the box is known; a step there would run along the box border. With `past`, it can go on past the edge of
 * the box: one new segment then joins it to the middle of the side it was dragged past (T-0156).
 */
export function moveSegment(points: readonly Point[], i: number, delta: Point, ends: RouteEnds = {}, past?: PastGaps): Point[] {
  const a = points[i];
  const b = points[i + 1];
  if (a === undefined || b === undefined) {
    return [...points];
  }

  const horizontal = same(a.y, b.y);
  const first = i === 0;
  const last = i + 1 === points.length - 1;
  const spans = [
    ...(first && ends.from !== undefined ? [spanOf(ends.from, horizontal, past?.from)] : []),
    ...(last && ends.to !== undefined ? [spanOf(ends.to, horizontal, past?.to)] : []),
  ];
  const line = nearestLine((horizontal ? a.y : a.x) + (horizontal ? delta.y : delta.x), spans);
  const onLine = (q: Point): Point => (horizontal ? { x: q.x, y: line } : { x: line, y: q.y });
  // The end of the dragged segment, or the new segment from the box to it, box first.
  const joined = (end: Point, box: Rect | undefined): Point[] => {
    if (box === undefined || past === undefined) {
      return [onLine(end)];
    }

    const { low, high } = spanOf(box, horizontal);
    if (line >= low - EPS && line <= high + EPS) {
      return [onLine(end)];
    }

    const side = line < low ? low : high;
    const middle = horizontal ? wholeOnSide(box.x, box.width, 0.5) : wholeOnSide(box.y, box.height, 0.5);
    return horizontal ? [{ x: middle, y: side }, { x: middle, y: line }] : [{ x: side, y: middle }, { x: line, y: middle }];
  };

  const head = first ? joined(a, ends.from) : [...points.slice(0, i + 1), onLine(a)];
  const tail = last ? joined(b, ends.to).reverse() : [onLine(b), ...points.slice(i + 1)];
  return simplify([...head, ...tail]);
}

/** The lines a segment attached to `box` may lie on: along the side (`low` to `high`), or at least `gap` past it. */
interface Span {
  low: number;
  high: number;
  gap: number;
}

function spanOf(box: Rect, horizontal: boolean, gap = Infinity): Span {
  return horizontal ? { low: box.y, high: box.y + box.height, gap } : { low: box.x, high: box.x + box.width, gap };
}

/** The line nearest to `wanted` that every span allows; the spans' edges are the only places it can jump to. */
function nearestLine(wanted: number, spans: readonly Span[]): number {
  const allowed = (v: number) => spans.every((s) => (v >= s.low - EPS && v <= s.high + EPS) || v <= s.low - s.gap + EPS || v >= s.high + s.gap - EPS);
  const candidates = [wanted, ...spans.flatMap((s) => [s.low, s.high, s.low - s.gap, s.high + s.gap])].filter((v) => Number.isFinite(v) && allowed(v));
  return candidates.sort((v, w) => Math.abs(v - wanted) - Math.abs(w - wanted))[0] ?? wanted;
}

/** True if points[i] is a real corner (not an end and not a point on a straight run, diagram-contract 4.2). */
export function isCorner(points: readonly Point[], i: number): boolean {
  const prev = points[i - 1];
  const p = points[i];
  const next = points[i + 1];
  return prev !== undefined && p !== undefined && next !== undefined && !((same(prev.x, p.x) && same(p.x, next.x)) || (same(prev.y, p.y) && same(p.y, next.y)));
}

/** Drag corner `i` to `to`; both of its segments follow. A neighbour that is an end gets a new step instead of moving. */
export function moveCorner(points: readonly Point[], i: number, to: Point): Point[] {
  if (i <= 0 || i >= points.length - 1) {
    return [...points];
  }

  const prev = points[i - 1]!;
  const corner = points[i]!;
  const next = points[i + 1]!;
  // Where the neighbour has to go so its segment to the moved corner stays orthogonal.
  const follow = (q: Point): Point => (same(q.y, corner.y) ? { x: q.x, y: to.y } : { x: to.x, y: q.y });
  // A step from an end that must stay: half way along the old segment, then across.
  const step = (end: Point): Point[] => {
    if (same(end.y, corner.y)) {
      const mid = (end.x + to.x) / 2;
      return [{ x: mid, y: end.y }, { x: mid, y: to.y }];
    }

    const mid = (end.y + to.y) / 2;
    return [{ x: end.x, y: mid }, { x: to.x, y: mid }];
  };

  const head = i - 1 === 0 ? [prev, ...step(prev)] : [...points.slice(0, i - 1), follow(prev)];
  const tail = i + 1 === points.length - 1 ? [...step(next).reverse(), next] : [follow(next), ...points.slice(i + 2)];
  return simplify([...head, to, ...tail]);
}

/** Alt-drag on segment `i` at `at`: a step with two new corners; the part from `at` on moves sideways by `delta`. */
export function insertStep(points: readonly Point[], i: number, at: Point, delta: Point): Point[] {
  const a = points[i];
  const b = points[i + 1];
  if (a === undefined || b === undefined) {
    return [...points];
  }

  const horizontal = isHorizontal(a, b);
  const shift = (q: Point): Point => (horizontal ? { x: q.x, y: q.y + delta.y } : { x: q.x + delta.x, y: q.y });
  const split = horizontal ? { x: at.x, y: a.y } : { x: a.x, y: at.y };
  // The next segment runs across, so the shifted corner stays in line with it; a last segment comes back to the target.
  const rest = i + 1 === points.length - 1 ? [shift(b), b] : [shift(b), ...points.slice(i + 2)];
  return simplify([...points.slice(0, i + 1), split, shift(split), ...rest]);
}

/**
 * Double-click on corner `i` removes a step. Inside the route the segment after the corner moves onto the line of the
 * segment before it. Next to an end, the end segment moves instead (its end slides along the box side), so nothing is
 * drawn along a box border. Nothing changes if the box side is too short to reach the other line.
 */
export function straightenCorner(points: readonly Point[], i: number, ends: RouteEnds = {}): Point[] {
  const prev = points[i - 1];
  const corner = points[i];
  const next = points[i + 1];
  if (prev === undefined || corner === undefined || next === undefined) {
    return [...points];
  }

  // The segment (from → to) moves sideways onto `onto`'s line.
  const move = (segment: number, from: Point, onto: Point): Point[] => {
    const delta = same(from.y, corner.y) && !same(from.x, corner.x) ? { x: 0, y: onto.y - corner.y } : { x: onto.x - corner.x, y: 0 };
    const moved = moveSegment(points, segment, delta, ends);
    return moved.length < simplify(points).length ? moved : [...points];
  };

  if (i === 1) {
    return move(0, prev, next);
  }

  if (i + 1 === points.length - 1) {
    return move(i, next, prev);
  }

  return moveSegment(points, i, same(prev.y, corner.y) ? { x: prev.x - corner.x, y: 0 } : { x: 0, y: prev.y - corner.y });
}

/**
 * The side of `box` for a dragged line end at `p` and the position along it (0–1). Outside the box the side `p` is
 * furthest beyond wins, so moving the pointer past a corner switches sides (D-88); inside, the nearest side. `gap` keeps
 * the end that far (diagram units) from the corners, or in the middle of a shorter side.
 */
export function slideOnBox(box: Rect, p: Point, gap = 0): { side: Side; position: number; point: Point } {
  const beyond: [Side, number][] = [
    ["top", box.y - p.y],
    ["bottom", p.y - (box.y + box.height)],
    ["left", box.x - p.x],
    ["right", p.x - (box.x + box.width)],
  ];
  beyond.sort((x, y) => y[1] - x[1]);
  const outside = beyond[0]![1] > 0;
  if (!outside) {
    // Inside (or on the border): the nearest side is the one p is least far inside of.
    beyond.sort((x, y) => Math.abs(x[1]) - Math.abs(y[1]));
  }

  const side = beyond[0]![0];
  const horizontal = side === "top" || side === "bottom";
  const length = horizontal ? box.width : box.height;
  const margin = Math.min(0.5, gap / length);
  const position = horizontal ? (p.x - box.x) / box.width : (p.y - box.y) / box.height;
  // Rounded first, then clamped inward, so the gap is never short.
  const rounded = Math.min(Math.floor((1 - margin) * 1000) / 1000, Math.max(Math.ceil(margin * 1000) / 1000, Math.round(position * 1000) / 1000));
  const point =
    side === "top" ? { x: wholeOnSide(box.x, box.width, rounded), y: box.y }
    : side === "bottom" ? { x: wholeOnSide(box.x, box.width, rounded), y: box.y + box.height }
    : side === "left" ? { x: box.x, y: wholeOnSide(box.y, box.height, rounded) }
    : { x: box.x + box.width, y: wholeOnSide(box.y, box.height, rounded) };
  return { side, position: rounded, point };
}

/** B-0001: the engine's anchor point, start + length × position in whole units (half away from zero), kept on the side. */
function wholeOnSide(start: number, length: number, position: number): number {
  const v = start + length * position;
  return Math.min(start + length, Math.max(start, Math.sign(v) * Math.round(Math.abs(v))));
}

/**
 * D-86: a line end on `side` of `box` snaps to the side's middle or to another line end on that side (so ends join) when
 * one is within `tolerance` along the side; otherwise it stays where it is. Ends closer than `gap` to a corner are not
 * snapped to (D-88).
 */
export function snapOnSide(box: Rect, slid: { side: Side; position: number; point: Point }, others: readonly Point[], tolerance: number, gap = 0): { side: Side; position: number; point: Point } {
  const horizontal = slid.side === "top" || slid.side === "bottom";
  const along = (p: Point) => (horizontal ? p.x : p.y);
  const [low, high] = horizontal ? [box.x, box.x + box.width] : [box.y, box.y + box.height];
  const clear = (p: Point) => along(p) >= low + gap - EPS && along(p) <= high - gap + EPS;
  const onSide = (p: Point) => (slid.side === "top" ? same(p.y, box.y) : slid.side === "bottom" ? same(p.y, box.y + box.height) : slid.side === "left" ? same(p.x, box.x) : same(p.x, box.x + box.width));
  const middle = horizontal ? { x: wholeOnSide(box.x, box.width, 0.5), y: slid.point.y } : { x: slid.point.x, y: wholeOnSide(box.y, box.height, 0.5) };
  const candidates = [middle, ...others.filter((p) => onSide(p) && clear(p))];
  let best: Point | undefined;
  for (const c of candidates) {
    const d = Math.abs(along(c) - along(slid.point));
    if (d <= tolerance && (best === undefined || d < Math.abs(along(best) - along(slid.point)))) {
      best = c;
    }
  }

  if (best === undefined) {
    return slid;
  }

  const point = horizontal ? { x: best.x, y: slid.point.y } : { x: slid.point.x, y: best.y };
  // The middle is position 0.5 exactly (its point is rounded to whole units, B-0001).
  const position = best === middle ? 0.5 : Math.round(((horizontal ? point.x - box.x : point.y - box.y) / (horizontal ? box.width : box.height)) * 1000) / 1000;
  return { side: slid.side, position: Math.min(1, Math.max(0, position)), point };
}

/**
 * D-92, as the engine clips a drawn line: it starts where it last leaves `from` and ends where it first enters `to`.
 * Running along a border, or up to one unit inside, does not count. Unchanged if nothing of the line would be left.
 */
export function clipToBoxes(points: readonly Point[], from: Rect | undefined, to: Rect | undefined): Point[] {
  const inner = (r: Rect): Rect => ({ x: r.x + 1, y: r.y + 1, width: Math.max(0, r.width - 2), height: Math.max(0, r.height - 2) });
  const into = (line: readonly Point[], box: Rect) => line.findIndex((p, i) => line[i + 1] !== undefined && crossesInterior(inner(box), p, line[i + 1]!));
  // The line up to where it first enters `box`.
  const upTo = (line: Point[], box: Rect | undefined): Point[] => {
    const i = box === undefined ? -1 : into(line, box);
    if (box === undefined || i < 0) {
      return line;
    }

    const [a, b] = [line[i]!, line[i + 1]!];
    const clamp = (v: number, low: number, size: number) => Math.min(low + size, Math.max(low, v));
    const entry = isHorizontal(a, b) ? { x: clamp(a.x, box.x, box.width), y: a.y } : { x: a.x, y: clamp(a.y, box.y, box.height) };
    // Starts inside or on the box: there is no entry to cut at.
    return i === 0 && same(entry.x, a.x) && same(entry.y, a.y) ? line : [...line.slice(0, i + 1), entry];
  };

  const start = upTo([...points].reverse(), from).reverse();
  const clipped = simplify(upTo(start, to));
  return clipped.length >= 2 ? clipped : [...points];
}

/** True if the orthogonal segment a → b runs through the inside of `box` (touching its border does not count). */
export function crossesInterior(box: Rect, a: Point, b: Point): boolean {
  const [x0, x1] = [Math.min(a.x, b.x), Math.max(a.x, b.x)];
  const [y0, y1] = [Math.min(a.y, b.y), Math.max(a.y, b.y)];
  return x1 > box.x + EPS && x0 < box.x + box.width - EPS && y1 > box.y + EPS && y0 < box.y + box.height - EPS;
}

/**
 * D-94: a drawn route after the box at one end (the start if `atStart`) moved by `delta`. Along the end segment, that
 * segment gets shorter or longer. Across it, the end segment moves sideways and the next segment gets shorter or
 * longer, unless the moved segment would cross one of `obstacles`: then the end segment gets a step `stepAt` units
 * from the box. A straight line (one segment) always gets the step, or one in its middle when it is too short. An end
 * segment that would get shorter than `stepAt` (no room for the marker) keeps its length: the corner after it moves
 * with the box instead, and the segment after that gets shorter or longer.
 */
export function followBox(points: readonly Point[], atStart: boolean, delta: Point, obstacles: readonly Rect[], stepAt: number): Point[] {
  const route = simplify(atStart ? points : [...points].reverse());
  const e = route[0];
  let n = route[1];
  if (e === undefined || n === undefined) {
    return [...points];
  }

  const horizontal = same(e.y, n.y);
  const moved = { x: e.x + delta.x, y: e.y + delta.y };
  const before = horizontal ? n.x - e.x : n.y - e.y;
  const after = horizontal ? n.x - moved.x : n.y - moved.y;
  // Needs a segment after the moved corner that can stretch without reaching the far anchor.
  if (route.length > 4 && (Math.sign(after) !== Math.sign(before) || Math.abs(after) < stepAt)) {
    const by = horizontal ? delta.x : delta.y;
    for (const i of [1, 2]) {
      const p = route[i]!;
      route[i] = horizontal ? { x: p.x + by, y: p.y } : { x: p.x, y: p.y + by };
    }

    n = route[1]!;
  }

  const across = horizontal ? delta.y : delta.x;
  let out: Point[];
  if (same(across, 0)) {
    out = [moved, ...route.slice(1)];
  } else {
    const shifted = horizontal ? { x: n.x, y: n.y + across } : { x: n.x + across, y: n.y };
    const crosses = route.length === 2 || obstacles.some((o) => crossesInterior(o, moved, shifted));
    const along = horizontal ? n.x - moved.x : n.y - moved.y;
    if (crosses && Math.abs(along) > stepAt) {
      const at = (horizontal ? moved.x : moved.y) + Math.sign(along) * stepAt;
      out = [moved, horizontal ? { x: at, y: moved.y } : { x: moved.x, y: at }, horizontal ? { x: at, y: e.y } : { x: e.x, y: at }, ...route.slice(1)];
    } else if (route.length > 2) {
      out = [moved, shifted, ...route.slice(2)];
    } else {
      const mid = (horizontal ? moved.x + n.x : moved.y + n.y) / 2;
      out = [moved, horizontal ? { x: mid, y: moved.y } : { x: moved.x, y: mid }, horizontal ? { x: mid, y: n.y } : { x: n.x, y: mid }, n];
    }
  }

  out = simplify(out);
  return atStart ? out : out.reverse();
}

/** A simple orthogonal path from `from` (leaving `side`) to `to`: straight when aligned, else one corner (D-48). */
export function simplePath(from: Point, side: Side, to: Point): Point[] {
  if (same(from.x, to.x) || same(from.y, to.y)) {
    return [from, to];
  }

  const corner = side === "left" || side === "right" ? { x: to.x, y: from.y } : { x: from.x, y: to.y };
  return [from, corner, to];
}

/**
 * D-97: the straight line between the facing sides of two boxes, at `at` across it, or undefined when the boxes do not
 * overlap across the line by more than `2 × gap`, the sides do not face each other, or another box is in the way. `at` is
 * clamped into the overlap (kept `gap` clear of the corners).
 */
export function straightLine(source: Rect, fromSide: Side, target: Rect, toSide: Side, at: number, gap: number, obstacles: readonly Rect[]): Point[] | undefined {
  const horizontal = fromSide === "left" || fromSide === "right";
  const facing =
    (fromSide === "right" && toSide === "left" && source.x + source.width <= target.x) ||
    (fromSide === "left" && toSide === "right" && target.x + target.width <= source.x) ||
    (fromSide === "bottom" && toSide === "top" && source.y + source.height <= target.y) ||
    (fromSide === "top" && toSide === "bottom" && target.y + target.height <= source.y);
  if (!facing) {
    return undefined;
  }

  const [low, high] = horizontal
    ? [Math.max(source.y, target.y) + gap, Math.min(source.y + source.height, target.y + target.height) - gap]
    : [Math.max(source.x, target.x) + gap, Math.min(source.x + source.width, target.x + target.width) - gap];
  if (low > high) {
    return undefined;
  }

  const c = Math.min(high, Math.max(low, at));
  const sideAt = (box: Rect, side: Side) => (side === "left" ? box.x : side === "right" ? box.x + box.width : side === "top" ? box.y : box.y + box.height);
  const line = horizontal
    ? [{ x: sideAt(source, fromSide), y: c }, { x: sideAt(target, toSide), y: c }]
    : [{ x: c, y: sideAt(source, fromSide) }, { x: c, y: sideAt(target, toSide) }];
  return obstacles.some((o) => crossesInterior(o, line[0]!, line[1]!)) ? undefined : line;
}

/**
 * D-97: the straight line between two boxes that overlap across it: horizontal between their facing left / right sides
 * when they overlap vertically, else vertical between top / bottom; at `at`'s y (or x), clamped into the overlap.
 */
export function straightBetween(source: Rect, target: Rect, at: Point, gap: number, obstacles: readonly Rect[]): Point[] | undefined {
  const [l, r] = source.x + source.width <= target.x ? (["right", "left"] as const) : (["left", "right"] as const);
  const [t, b] = source.y + source.height <= target.y ? (["bottom", "top"] as const) : (["top", "bottom"] as const);
  return straightLine(source, l, target, r, at.y, gap, obstacles) ?? straightLine(source, t, target, b, at.x, gap, obstacles);
}
