import { describe, expect, it } from "vitest";
import { endSegment, isWhole, visibleParts, type LineInput } from "../src/sharedLines";

const p = (x: number, y: number) => ({ x, y });
const line = (id: string, dashed: boolean, ...points: [number, number][]): LineInput => ({ id, dashed, points: points.map(([x, y]) => p(x, y)) });

describe("visibleParts (T-0105)", () => {
  it("keeps a line that shares nothing exactly as it is", () => {
    const a = line("a", true, [0, 0], [0, 50], [80, 50]);
    const parts = visibleParts([a]).get("a")!;
    expect(parts).toEqual([a.points]);
    expect(isWhole(a.points, parts)).toBe(true);
  });

  it("draws the trunk two dashed lines share once: the second line only draws its own branch", () => {
    // Both run up the trunk x = 100 from y = 200 to y = 0; b joins it from the right at y = 150.
    const a = line("a", true, [100, 200], [100, 0]);
    const b = line("b", true, [200, 150], [100, 150], [100, 0]);
    const parts = visibleParts([a, b]);
    expect(parts.get("a")).toEqual([a.points]);
    expect(parts.get("b")).toEqual([[p(200, 150), p(100, 150)]]);
    expect(isWhole(b.points, parts.get("b")!)).toBe(false);
  });

  it("splits a segment that overlaps an earlier one in the middle", () => {
    const a = line("a", false, [40, 10], [60, 10]);
    const b = line("b", false, [0, 10], [100, 10]);
    expect(visibleParts([a, b]).get("b")).toEqual([[p(0, 10), p(40, 10)], [p(60, 10), p(100, 10)]]);
  });

  it("keeps the direction of a line drawn the other way", () => {
    const a = line("a", false, [40, 10], [60, 10]);
    const b = line("b", false, [100, 10], [0, 10]);
    expect(visibleParts([a, b]).get("b")).toEqual([[p(100, 10), p(60, 10)], [p(40, 10), p(0, 10)]]);
  });

  it("does not merge a solid and a dashed line on the same path", () => {
    const a = line("a", false, [0, 0], [100, 0]);
    const b = line("b", true, [0, 0], [100, 0]);
    expect(visibleParts([a, b]).get("b")).toEqual([b.points]);
  });

  it("gives nothing to draw for a line wholly covered by an earlier one", () => {
    const a = line("a", true, [0, 0], [100, 0]);
    const b = line("b", true, [20, 0], [80, 0]);
    expect(visibleParts([a, b]).get("b")).toEqual([]);
  });

  it("draws a selected line whole, and it takes nothing from the others", () => {
    const a = line("a", true, [0, 0], [100, 0]);
    const b = line("b", true, [0, 0], [100, 0]);
    const parts = visibleParts([a, b], new Set(["a"]));
    expect(parts.get("a")).toEqual([a.points]);
    expect(parts.get("b")).toEqual([b.points]);
  });

  it("continues one polyline across corners and zero-length segments", () => {
    const a = line("a", false, [0, 0], [0, 50], [0, 50], [80, 50]);
    const parts = visibleParts([a]).get("a")!;
    expect(parts).toEqual([[p(0, 0), p(0, 50), p(80, 50)]]);
    expect(isWhole(a.points, parts)).toBe(true);
  });

  it("treats points closer than the tolerance as one, so such a line still counts as whole", () => {
    const a = line("a", false, [10, 0], [10, 1e-9], [10, 50]);
    expect(isWhole(a.points, visibleParts([a]).get("a")!)).toBe(true);
  });

  it("gives end markers the nearest segment with a length", () => {
    const pts = [p(0, 0), p(0, 0), p(0, 40), p(30, 40), p(30, 40)];
    expect(endSegment(pts, false)).toEqual([p(0, 0), p(0, 40)]);
    expect(endSegment(pts, true)).toEqual([p(0, 40), p(30, 40)]);
    expect(endSegment([p(1, 1)], true)).toBeUndefined();
  });
});
