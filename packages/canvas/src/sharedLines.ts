// T-0105: lines that run along the same path draw the shared part once, so overlapping dashed lines stay clearly dashed.
// The SVG export does the same (SvgExporter.SharedLines); keep both in step.

import type { Point } from "@csd/contract";

/** One line to draw: its route and whether it is dashed (only lines that look the same share parts). */
export interface LineInput {
  readonly id: string;
  readonly points: readonly Point[];
  readonly dashed: boolean;
}

const EPS = 1e-6;
/** Leftover pieces shorter than this are not drawn. */
const MIN_PIECE = 1e-3;

/**
 * For each line, in order, the parts of its route that no earlier line of the same style already covers, as polylines.
 * A line with nothing shared gets its own points back, unchanged. Lines listed in `full` (selected ones) are drawn whole and
 * neither take parts from nor give parts to the others.
 */
export function visibleParts(lines: readonly LineInput[], full: ReadonlySet<string> = new Set()): Map<string, Point[][]> {
  const taken = new Map<string, [number, number][]>();
  const result = new Map<string, Point[][]>();
  for (const line of lines) {
    if (full.has(line.id)) {
      result.set(line.id, [line.points.slice()]);
      continue;
    }

    const pieces: Point[][] = [];
    let current: Point[] | undefined;
    const close = () => {
      if (current !== undefined) {
        pieces.push(current);
        current = undefined;
      }
    };

    const own: [string, number, number][] = [];
    for (let i = 0; i + 1 < line.points.length; i++) {
      const a = line.points[i]!;
      const b = line.points[i + 1]!;
      const axis = axisOf(a, b);
      if (axis === undefined) {
        // Not horizontal or vertical: never shared.
        current = extend(current, a, b, close);
        continue;
      }

      const horizontal = axis === "h";
      const [from, to] = horizontal ? [a.x, b.x] : [a.y, b.y];
      if (Math.abs(to - from) < EPS) {
        continue; // A zero-length segment joins its neighbours.
      }

      // Exact coordinates: the engine writes whole diagram units, so lines on one path have equal coordinates.
      const key = `${line.dashed ? "d" : "s"}${axis}${horizontal ? a.y : a.x}`;
      const lo = Math.min(from, to);
      const hi = Math.max(from, to);
      own.push([key, lo, hi]);
      const free = subtract(lo, hi, taken.get(key) ?? []);
      const ordered = from <= to ? free : free.map(([s, e]) => [e, s] as [number, number]).reverse();
      if (ordered.length === 0) {
        close();
        continue;
      }

      for (const [s, e] of ordered) {
        const ps = horizontal ? { x: s, y: a.y } : { x: a.x, y: s };
        const pe = horizontal ? { x: e, y: a.y } : { x: a.x, y: e };
        // A free part that starts where the segment starts keeps the segment's own start point (exact output when nothing is shared).
        current = extend(current, s === from ? a : ps, e === to ? b : pe, close);
      }
    }

    close();
    for (const [key, lo, hi] of own) {
      const list = taken.get(key);
      if (list === undefined) {
        taken.set(key, [[lo, hi]]);
      } else {
        list.push([lo, hi]);
      }
    }

    result.set(line.id, pieces);
  }

  return result;
}

/** True if `parts` is exactly the line's own route (nothing was shared). */
export function isWhole(points: readonly Point[], parts: readonly Point[][]): boolean {
  if (parts.length !== 1) {
    return false;
  }

  // Same tolerance as visibleParts, which skips segments shorter than EPS.
  const route: Point[] = [];
  for (const p of points) {
    const last = route[route.length - 1];
    if (last === undefined || Math.abs(p.x - last.x) >= EPS || Math.abs(p.y - last.y) >= EPS) {
      route.push(p);
    }
  }

  const part = parts[0]!;
  return part.length === route.length && part.every((p, i) => Math.abs(p.x - route[i]!.x) < EPS && Math.abs(p.y - route[i]!.y) < EPS);
}

/** The first segment of the route with a length (the last one when `atEnd`), so an end marker keeps its direction. */
export function endSegment(points: readonly Point[], atEnd: boolean): [Point, Point] | undefined {
  const ordered = atEnd ? [...points].reverse() : points;
  const first = ordered[0];
  const next = ordered.find((p) => first !== undefined && (Math.abs(p.x - first.x) >= EPS || Math.abs(p.y - first.y) >= EPS));
  if (first === undefined || next === undefined) {
    return undefined;
  }

  return atEnd ? [next, first] : [first, next];
}

function axisOf(a: Point, b: Point): "h" | "v" | undefined {
  return Math.abs(a.y - b.y) < EPS ? "h" : Math.abs(a.x - b.x) < EPS ? "v" : undefined;
}

/** Continues the polyline `current` with the segment a → b, or starts a new one when it does not start where `current` ends. */
function extend(current: Point[] | undefined, a: Point, b: Point, close: () => void): Point[] {
  const last = current?.[current.length - 1];
  if (current !== undefined && last !== undefined && Math.abs(last.x - a.x) < EPS && Math.abs(last.y - a.y) < EPS) {
    current.push(b);
    return current;
  }

  close();
  return [a, b];
}

/** [lo, hi] minus the union of `taken`, ascending; pieces shorter than MIN_PIECE are dropped. */
function subtract(lo: number, hi: number, taken: readonly [number, number][]): [number, number][] {
  const covering = taken.filter(([s, e]) => e > lo + EPS && s < hi - EPS).sort((p, q) => p[0] - q[0]);
  const free: [number, number][] = [];
  let at = lo;
  for (const [s, e] of covering) {
    if (s > at + MIN_PIECE) {
      free.push([at, s]);
    }

    at = Math.max(at, e);
  }

  if (hi > at + MIN_PIECE) {
    free.push([at, hi]);
  }

  return free;
}
