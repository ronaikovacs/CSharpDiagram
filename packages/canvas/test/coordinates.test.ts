import { describe, expect, it } from "vitest";
import { GestureController } from "../src/gestures";
import { fit, PanDrag, pansWith } from "../src/viewport";
import { abstractFactory, NS } from "./fixture";

describe("edit coordinates", () => {
  it("drags produce whole diagram units", () => {
    const model = abstractFactory();
    const box = model.boxes.find((b) => b.id === `${NS}IGuiFactory`)!;
    const c = new GestureController(model);
    c.down({ id: box.id, part: "header" }, { x: 0.3, y: 0.3 }, {});
    c.move({ x: 20.6, y: 10.1 });
    const result = c.up({ x: 20.6, y: 10.1 });
    // IGuiFactory has lines with drawn routes, so the move comes first in a batch (D-94).
    expect((result as { edit: { edits: unknown[] } }).edit.edits[0]).toMatchObject({ kind: "moveBox", x: box.bounds.x + 20, y: box.bounds.y + 10 });
  });
});

describe("panning (D-68)", () => {
  it("pans with the right and middle buttons, not the left", () => {
    expect([0, 1, 2].map(pansWith)).toEqual([false, true, true]);
  });

  it("a right-click that hardly moves is a click; a longer move is a drag", () => {
    const drag = new PanDrag({ x: 10, y: 10 });
    expect(drag.move({ x: 12, y: 11 })).toEqual({ x: 2, y: 1 });
    expect(drag.dragged).toBe(false);
    expect(drag.move({ x: 20, y: 11 })).toEqual({ x: 8, y: 0 });
    expect(drag.dragged).toBe(true);
    drag.move({ x: 10, y: 10 });
    expect(drag.dragged).toBe(true);
  });
});

describe("fit", () => {
  it("keeps the room for the palette bar free above the diagram", () => {
    const bounds = { x: 0, y: 0, width: 100, height: 100 };
    expect(fit(bounds, 400, 300)).toEqual({ zoom: 1, offsetX: 150, offsetY: 100 });
    // 40 above, the rest centred: (300 - 40 - 100) / 2 + 40.
    expect(fit(bounds, 400, 300, 20, 40)).toEqual({ zoom: 1, offsetX: 150, offsetY: 120 });
    // A short view shrinks the diagram into what is left below the bar.
    expect(fit(bounds, 400, 180, 20, 40).zoom).toBe(1);
    expect(fit(bounds, 400, 160, 20, 40).zoom).toBeCloseTo(0.8);
  });
});
