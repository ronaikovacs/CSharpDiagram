import { describe, expect, it } from "vitest";
import { GestureController } from "../src/gestures";
import { abstractFactory, NS } from "./fixture";

describe("edit coordinates", () => {
  it("drags produce whole diagram units", () => {
    const model = abstractFactory();
    const box = model.boxes.find((b) => b.id === `${NS}IGuiFactory`)!;
    const c = new GestureController(model);
    c.down({ id: box.id, part: "header" }, { x: 0.3, y: 0.3 }, {});
    c.move({ x: 20.6, y: 10.1 });
    const result = c.up({ x: 20.6, y: 10.1 });
    expect(result).toMatchObject({ edit: { kind: "moveBox", x: box.bounds.x + 20, y: box.bounds.y + 10 } });
  });
});
