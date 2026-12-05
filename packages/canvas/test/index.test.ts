import { describe, expect, it } from "vitest";
import { canvasProtocolVersion } from "../src/index";

describe("canvas", () => {
  it("speaks the contract version", () => {
    expect(canvasProtocolVersion()).toBe("0.1");
  });
});
