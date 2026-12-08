// Orthogonal polyline operations of app-decisions "Route editing". All keep the polyline orthogonal and its two ends where
// they are (on the boxes); the engine turns the result into canonical From / Draw / To (csd-syntax 4.7).
import type { Point, Rect, Side } from "@csd/contract";

const EPS = 1e-6;

const same = (a: number, b: number) => Math.abs(a - b) < EPS;

export function isHorizontal(a: Point, b: Point): boolean {
  return same(a.y, b.y) && !same(a.x, b.x);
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

/** Clamps a sideways shift so a point on `box`'s side stays on that side. */
function clampShift(shift: number, value: number, low: number, high: number): number {
  return Math.min(high - value, Math.max(low - value, shift));
}

/**
 * Drag segment `i` (points[i] → points[i+1]) sideways by `delta`. A middle segment's moved copy is joined to the old
 * points by steps across; where a neighbouring segment runs across anyway, `simplify` merges the step into it, so
 * neighbours stretch. A first or last segment slides its end along the box side instead (a new anchor), clamped to the
 * side when the box is known; a step there would run along the box border.
 */
export function moveSegment(points: readonly Point[], i: number, delta: Point, ends: RouteEnds = {}): Point[] {
  const a = points[i];
  const b = points[i + 1];
  if (a === undefined || b === undefined) {
    return [...points];
  }

  const horizontal = same(a.y, b.y);
  const first = i === 0;
  const last = i + 1 === points.length - 1;
  let d = horizontal ? delta.y : delta.x;
  for (const [end, box] of [[first ? a : undefined, ends.from], [last ? b : undefined, ends.to]] as const) {
    if (end !== undefined && box !== undefined) {
      d = horizontal ? clampShift(d, end.y, box.y, box.y + box.height) : clampShift(d, end.x, box.x, box.x + box.width);
    }
  }

  const shift = (q: Point): Point => (horizontal ? { x: q.x, y: q.y + d } : { x: q.x + d, y: q.y });
  const head = first ? [] : points.slice(0, i + 1);
  const tail = last ? [] : points.slice(i + 1);
  return simplify([...head, shift(a), shift(b), ...tail]);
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
    side === "top" ? { x: box.x + box.width * rounded, y: box.y }
    : side === "bottom" ? { x: box.x + box.width * rounded, y: box.y + box.height }
    : side === "left" ? { x: box.x, y: box.y + box.height * rounded }
    : { x: box.x + box.width, y: box.y + box.height * rounded };
  return { side, position: rounded, point };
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
  const middle = horizontal ? { x: box.x + box.width / 2, y: slid.point.y } : { x: slid.point.x, y: box.y + box.height / 2 };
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
  const position = Math.round(((horizontal ? point.x - box.x : point.y - box.y) / (horizontal ? box.width : box.height)) * 1000) / 1000;
  return { side: slid.side, position: Math.min(1, Math.max(0, position)), point };
}

/** A simple orthogonal path from `from` (leaving `side`) to `to`: straight when aligned, else one corner (D-48). */
export function simplePath(from: Point, side: Side, to: Point): Point[] {
  if (same(from.x, to.x) || same(from.y, to.y)) {
    return [from, to];
  }

  const corner = side === "left" || side === "right" ? { x: to.x, y: from.y } : { x: from.x, y: to.y };
  return [from, corner, to];
}
