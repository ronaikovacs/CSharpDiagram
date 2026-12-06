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

/**
 * Drag segment `i` (points[i] → points[i+1]) sideways by `delta`. The moved copy is joined to the old points by steps
 * across; where a neighbouring segment runs across anyway, `simplify` merges the step into it, so neighbours stretch and
 * the two ends stay where they are.
 */
export function moveSegment(points: readonly Point[], i: number, delta: Point): Point[] {
  const a = points[i];
  const b = points[i + 1];
  if (a === undefined || b === undefined) {
    return [...points];
  }

  const horizontal = same(a.y, b.y);
  const shift = (q: Point): Point => (horizontal ? { x: q.x, y: q.y + delta.y } : { x: q.x + delta.x, y: q.y });
  return simplify([...points.slice(0, i + 1), shift(a), shift(b), ...points.slice(i + 1)]);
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

/** Double-click on corner `i`: the segment after it is moved onto the line of the segment before it, removing a step. */
export function straightenCorner(points: readonly Point[], i: number): Point[] {
  const prev = points[i - 1];
  const corner = points[i];
  const next = points[i + 1];
  if (prev === undefined || corner === undefined || next === undefined) {
    return [...points];
  }

  const prevHorizontal = same(prev.y, corner.y);
  // Moving the segment (corner → next) sideways onto prev's line removes the corner and the segment before it.
  const delta = prevHorizontal ? { x: prev.x - corner.x, y: 0 } : { x: 0, y: prev.y - corner.y };
  if (i + 1 === points.length - 1) {
    return [...points];
  }

  return moveSegment(points, i, delta);
}

/** The side of `box` nearest to `p` and the position along it (0–1), for dragging a line end. */
export function slideOnBox(box: Rect, p: Point): { side: Side; position: number; point: Point } {
  const sides: [Side, number][] = [
    ["top", Math.abs(p.y - box.y)],
    ["bottom", Math.abs(p.y - (box.y + box.height))],
    ["left", Math.abs(p.x - box.x)],
    ["right", Math.abs(p.x - (box.x + box.width))],
  ];
  sides.sort((x, y) => x[1] - y[1]);
  const side = sides[0]![0];
  const horizontal = side === "top" || side === "bottom";
  const position = Math.min(1, Math.max(0, horizontal ? (p.x - box.x) / box.width : (p.y - box.y) / box.height));
  const rounded = Math.round(position * 1000) / 1000;
  const point =
    side === "top" ? { x: box.x + box.width * rounded, y: box.y }
    : side === "bottom" ? { x: box.x + box.width * rounded, y: box.y + box.height }
    : side === "left" ? { x: box.x, y: box.y + box.height * rounded }
    : { x: box.x + box.width, y: box.y + box.height * rounded };
  return { side, position: rounded, point };
}

/** A simple orthogonal path from `from` (leaving `side`) to `to`: straight when aligned, else one corner (D-48). */
export function simplePath(from: Point, side: Side, to: Point): Point[] {
  if (same(from.x, to.x) || same(from.y, to.y)) {
    return [from, to];
  }

  const corner = side === "left" || side === "right" ? { x: to.x, y: from.y } : { x: from.x, y: to.y };
  return [from, corner, to];
}
