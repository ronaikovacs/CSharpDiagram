import { describe, expect, it } from "vitest";
import { MessageBridge } from "../src/bridge";

describe("MessageBridge", () => {
  it("passes renamed ids on as a map (D-110)", () => {
    const bridge = new MessageBridge(() => {});
    const received = bridge.receive({ type: "renamed", ids: [{ from: "A::b", to: "A::c" }, { from: "association:A::b", to: "association:A::c" }] });
    expect(received.redraw).toBe(true);
    expect([...(received.renamed ?? [])]).toEqual([
      ["A::b", "A::c"],
      ["association:A::b", "association:A::c"],
    ]);
  });
});
