import type { Point } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { clipToBoxes, insertStep, moveCorner, moveSegment, simplePath, simplify, slideOnBox, snapOnSide, straightenCorner, followBox, straightBetween, straightLine } from "../src/routeEditing";

const P = (x: number, y: number): Point => ({ x, y });

/** Every segment is horizontal or vertical. */
function expectOrthogonal(points: Point[]): void {
  for (let i = 0; i + 1 < points.length; i++) {
    const a = points[i]!;
    const b = points[i + 1]!;
    expect(a.x === b.x || a.y === b.y, `segment ${i}: ${JSON.stringify(a)} â†’ ${JSON.stringify(b)}`).toBe(true);
  }
}

// Leaves a box's right side at (100, 30), goes right, down, right into the target's left side at (300, 130).
const route = [P(100, 30), P(150, 30), P(150, 130), P(300, 130)];

describe("route editing", () => {
  it("simplify drops duplicates and straight-through points", () => {
    expect(simplify([P(0, 0), P(0, 0), P(10, 0), P(20, 0), P(20, 5)])).toEqual([P(0, 0), P(20, 0), P(20, 5)]);
  });

  it("moves a middle segment sideways", () => {
    const moved = moveSegment(route, 1, P(30, 99));
    expect(moved).toEqual([P(100, 30), P(180, 30), P(180, 130), P(300, 130)]);
  });

  it("moving an end segment slides its end along the box side", () => {
    const moved = moveSegment(route, 0, P(0, 20), { from: { x: 0, y: 0, width: 100, height: 60 } });
    expectOrthogonal(moved);
    expect(moved).toEqual([P(100, 50), P(150, 50), P(150, 130), P(300, 130)]);
  });

  it("an end slid along the side stops at the box corner", () => {
    const moved = moveSegment(route, 0, P(0, 100), { from: { x: 0, y: 0, width: 100, height: 60 } });
    expect(moved[0]).toEqual(P(100, 60));
  });

  describe("an end segment dragged past its box (T-0156)", () => {
    const from = { x: 0, y: 0, width: 100, height: 60 };
    const to = { x: 300, y: 100, width: 100, height: 60 };
    const past = { from: 10, to: 20 };

    it("the first segment is joined to the side it was dragged past", () => {
      expect(moveSegment(route, 0, P(0, 60), { from, to }, past)).toEqual([P(50, 60), P(50, 90), P(150, 90), P(150, 130), P(300, 130)]);
      expect(moveSegment(route, 0, P(0, -60), { from, to }, past)).toEqual([P(50, 0), P(50, -30), P(150, -30), P(150, 130), P(300, 130)]);
    });

    it("the last segment too: the new segment ends at the box", () => {
      expect(moveSegment(route, 2, P(0, 70), { from, to }, past)).toEqual([P(100, 30), P(150, 30), P(150, 200), P(350, 200), P(350, 160)]);
      expect(moveSegment(route, 2, P(0, -60), { from, to }, past)).toEqual([P(100, 30), P(150, 30), P(150, 70), P(350, 70), P(350, 100)]);
    });

    it("vertical segments go past the left and right sides", () => {
      const down = [P(50, 60), P(50, 80), P(200, 80), P(200, 200)];
      expect(moveSegment(down, 0, P(-90, 0), { from }, past)).toEqual([P(0, 30), P(-40, 30), P(-40, 80), P(200, 80), P(200, 200)]);
      expect(moveSegment(down, 0, P(70, 0), { from }, past)).toEqual([P(100, 30), P(120, 30), P(120, 80), P(200, 80), P(200, 200)]);
    });

    it("the new segment has its minimum length; nearer the box the end stays at the edge", () => {
      expect(moveSegment(route, 2, P(0, 38), { from, to }, past).at(-1)).toEqual(P(300, 160));
      expect(moveSegment(route, 2, P(0, 42), { from, to }, past).slice(-2)).toEqual([P(350, 180), P(350, 160)]);
    });

    it("is clipped where it reaches a box, as the engine does (D-92)", () => {
      const line = moveSegment([P(100, 30), P(350, 30), P(350, 100)], 0, P(0, 100), { from, to }, past);
      expect(clipToBoxes(line, from, to)).toEqual([P(50, 60), P(50, 130), P(300, 130)]);
      expect(clipToBoxes([P(100, 30), P(150, 30), P(150, 40), P(-20, 40), P(-20, 130), P(300, 130)], from, to)).toEqual([P(0, 40), P(-20, 40), P(-20, 130), P(300, 130)]);
      expect(clipToBoxes(route, from, to)).toEqual(route);
    });

    it("a line of one segment is joined to each box it is dragged past", () => {
      const line = [P(100, 30), P(300, 30)];
      const level = { x: 300, y: 0, width: 100, height: 60 };
      const tall = { x: 300, y: 0, width: 100, height: 200 };
      expect(moveSegment(line, 0, P(0, 70), { from, to: level }, past)).toEqual([P(50, 60), P(50, 100), P(350, 100), P(350, 60)]);
      expect(moveSegment(line, 0, P(0, 70), { from, to: tall }, past)).toEqual([P(50, 60), P(50, 100), P(300, 100)]);
      // 72 is clear of the source, but too near the target: both ends have to fit.
      expect(moveSegment(line, 0, P(0, 42), { from, to: level }, past)).toEqual([P(50, 60), P(50, 80), P(350, 80), P(350, 60)]);
    });
  });

  it("the reviewer's case: no stub along the border", () => {
    const moved = moveSegment([P(100, 30), P(200, 30), P(200, 100), P(300, 100)], 0, P(0, 20), { from: { x: 0, y: 0, width: 100, height: 80 } });
    expect(moved).toEqual([P(100, 50), P(200, 50), P(200, 100), P(300, 100)]);
  });

  it("moves a corner with both segments", () => {
    const moved = moveCorner([P(0, 0), P(0, 50), P(100, 50), P(100, 100), P(200, 100)], 2, P(120, 70));
    expectOrthogonal(moved);
    expect(moved).toEqual([P(0, 0), P(0, 70), P(120, 70), P(120, 100), P(200, 100)]);
  });

  it("moving a corner next to an end keeps the end", () => {
    const moved = moveCorner(route, 1, P(170, 60));
    expectOrthogonal(moved);
    expect(moved[0]).toEqual(P(100, 30));
    expect(moved[moved.length - 1]).toEqual(P(300, 130));
    expect(moved).toContainEqual(P(170, 60));
  });

  it("inserts a step with two new corners", () => {
    const stepped = insertStep(route, 2, P(200, 130), P(0, -40));
    expectOrthogonal(stepped);
    expect(stepped).toEqual([P(100, 30), P(150, 30), P(150, 130), P(200, 130), P(200, 90), P(300, 90), P(300, 130)]);
  });

  it("inserting a step in a middle segment keeps the next segment in line", () => {
    const stepped = insertStep(route, 1, P(150, 80), P(25, 0));
    expectOrthogonal(stepped);
    expect(stepped).toEqual([P(100, 30), P(150, 30), P(150, 80), P(175, 80), P(175, 130), P(300, 130)]);
  });

  it("straightening a corner removes a step", () => {
    const zig = [P(0, 0), P(50, 0), P(50, 10), P(100, 10), P(100, 60)];
    const straight = straightenCorner(zig, 2);
    expectOrthogonal(straight);
    expect(straight).toEqual([P(0, 0), P(100, 0), P(100, 60)]);
  });

  it("straightening the first or last corner moves the end segment", () => {
    const from = { x: 0, y: 0, width: 100, height: 60 };
    const to = { x: 300, y: 100, width: 100, height: 60 };
    expect(straightenCorner(route, 1, { from, to })).toEqual([P(100, 30), P(150, 30), P(150, 130), P(300, 130)]);
    const z = [P(100, 30), P(200, 30), P(200, 50), P(300, 50)];
    expect(straightenCorner(z, 1, { from, to: { x: 300, y: 0, width: 100, height: 60 } })).toEqual([P(100, 50), P(300, 50)]);
    expect(straightenCorner(z, 2, { from, to: { x: 300, y: 0, width: 100, height: 60 } })).toEqual([P(100, 30), P(300, 30)]);
  });

  it("slides an end along the nearest side", () => {
    expect(slideOnBox({ x: 0, y: 0, width: 100, height: 50 }, P(25, -3))).toEqual({ side: "top", position: 0.25, point: P(25, 0) });
    expect(slideOnBox({ x: 0, y: 0, width: 100, height: 50 }, P(104, 40))).toEqual({ side: "right", position: 0.8, point: P(100, 40) });
  });

  it("outside the box, the side the pointer is furthest beyond wins (D-88)", () => {
    const box = { x: 0, y: 0, width: 100, height: 50 };
    // Above the top line but further left of the box: the left side, not the top-left corner.
    expect(slideOnBox(box, P(-20, -5)).side).toBe("left");
    expect(slideOnBox(box, P(-5, -20)).side).toBe("top");
    // Far right at the top's height: the right side (the top's line is nearer, but the pointer is beyond the right).
    expect(slideOnBox(box, P(130, 0)).side).toBe("right");
  });

  it("does not snap onto an end inside the corner gap (D-88)", () => {
    const box = { x: 0, y: 0, width: 100, height: 50 };
    const slid = slideOnBox(box, P(14, -10), 12);
    expect(snapOnSide(box, slid, [P(0, 0)], 20, 12)).toEqual(slid);
    expect(snapOnSide(box, slid, [P(20, 0)], 20, 12).point).toEqual(P(20, 0));
  });

  it("keeps a dragged end away from the corners (D-88)", () => {
    const box = { x: 0, y: 0, width: 100, height: 50 };
    expect(slideOnBox(box, P(-20, -5), 12)).toEqual({ side: "left", position: 0.24, point: P(0, 12) });
    expect(slideOnBox(box, P(99, -10), 12)).toEqual({ side: "top", position: 0.88, point: P(88, 0) });
    // Rounded inward: 12 / 70 is 0.1714…, so 0.172, never short of the gap.
    expect(slideOnBox({ x: 0, y: 0, width: 70, height: 50 }, P(0, -10), 12).position).toBe(0.172);
    // A side shorter than two gaps: the middle.
    expect(slideOnBox({ x: 0, y: 0, width: 100, height: 20 }, P(-20, 0), 12)).toEqual({ side: "left", position: 0.5, point: P(0, 10) });
  });

  describe("a drawn route follows a moved box (D-94)", () => {
    // From a box on the left: right 100, down 80, right 100 to the target.
    const route = [P(100, 50), P(200, 50), P(200, 130), P(300, 130)];

    it("moving along the end segment makes it shorter or longer", () => {
      expect(followBox(route, true, P(30, 0), [], 22)).toEqual([P(130, 50), P(200, 50), P(200, 130), P(300, 130)]);
      expect(followBox(route, false, P(40, 0), [], 22)).toEqual([P(100, 50), P(200, 50), P(200, 130), P(340, 130)]);
    });

    it("moving across moves the end segment and stretches the next one", () => {
      expect(followBox(route, true, P(0, 20), [], 22)).toEqual([P(100, 70), P(200, 70), P(200, 130), P(300, 130)]);
      expect(followBox(route, false, P(0, -30), [], 22)).toEqual([P(100, 50), P(200, 50), P(200, 100), P(300, 100)]);
    });

    it("a step close to the box when the moved segment would cross another box", () => {
      const other = { x: 140, y: 60, width: 40, height: 20 };
      expect(followBox(route, true, P(0, 20), [other], 22)).toEqual([P(100, 70), P(122, 70), P(122, 50), P(200, 50), P(200, 130), P(300, 130)]);
    });

    it("an end segment too short for the marker keeps its length; the corner moves instead", () => {
      // The last segment (100 long) would get 10 long: the corner before it moves with the box, the middle one shortens.
      const down = [P(100, 50), P(200, 50), P(200, 130), P(300, 130), P(300, 230)];
      expect(followBox(down, false, P(0, -90), [], 22)).toEqual([P(100, 50), P(200, 50), P(200, 40), P(300, 40), P(300, 140)]);
    });

    it("a straight line always gets the step", () => {
      expect(followBox([P(100, 50), P(300, 50)], false, P(0, 40), [], 22)).toEqual([P(100, 50), P(278, 50), P(278, 90), P(300, 90)]);
    });
  });

  it("simple paths are straight or have one corner", () => {
    expect(simplePath(P(0, 0), "right", P(50, 0))).toEqual([P(0, 0), P(50, 0)]);
    expect(simplePath(P(0, 0), "right", P(50, 40))).toEqual([P(0, 0), P(50, 0), P(50, 40)]);
    expect(simplePath(P(0, 0), "bottom", P(50, 40))).toEqual([P(0, 0), P(0, 40), P(50, 40)]);
  });
});

describe("straightLine (D-97)", () => {
  const a = { x: 0, y: 200, width: 100, height: 100 };
  const b = { x: 300, y: 250, width: 100, height: 150 };
  it("joins facing sides inside the overlap, clear of the corners", () => {
    expect(straightLine(a, "right", b, "left", 270, 12, [])).toEqual([{ x: 100, y: 270 }, { x: 300, y: 270 }]);
    expect(straightLine(a, "right", b, "left", 0, 12, [])).toEqual([{ x: 100, y: 262 }, { x: 300, y: 262 }]);
  });

  it("needs facing sides, enough overlap and a free way", () => {
    expect(straightLine(a, "left", b, "right", 270, 12, [])).toBeUndefined();
    expect(straightLine(a, "right", { ...b, y: 290 }, "left", 295, 12, [])).toBeUndefined();
    expect(straightLine(a, "right", b, "left", 270, 12, [{ x: 150, y: 260, width: 50, height: 50 }])).toBeUndefined();
    expect(straightLine({ x: 0, y: 0, width: 100, height: 50 }, "bottom", { x: 50, y: 200, width: 100, height: 50 }, "top", 75, 12, [])).toEqual([{ x: 75, y: 50 }, { x: 75, y: 200 }]);
  });
});

describe("straightBetween (D-97)", () => {
  it("prefers a horizontal line, then a vertical one, in either order of the boxes", () => {
    const a = { x: 0, y: 200, width: 100, height: 100 };
    const b = { x: 300, y: 250, width: 100, height: 150 };
    expect(straightBetween(a, b, { x: 0, y: 270 }, 12, [])).toEqual([{ x: 100, y: 270 }, { x: 300, y: 270 }]);
    expect(straightBetween(b, a, { x: 0, y: 270 }, 12, [])).toEqual([{ x: 300, y: 270 }, { x: 100, y: 270 }]);
    const below = { x: 50, y: 400, width: 100, height: 50 };
    expect(straightBetween(a, below, { x: 80, y: 300 }, 12, [])).toEqual([{ x: 80, y: 300 }, { x: 80, y: 400 }]);
    expect(straightBetween(below, a, { x: 80, y: 400 }, 12, [])).toEqual([{ x: 80, y: 400 }, { x: 80, y: 300 }]);
    expect(straightBetween(a, { x: 300, y: 400, width: 50, height: 50 }, { x: 0, y: 0 }, 12, [])).toBeUndefined();
  });
});
