import type { TextMetrics } from "@csd/contract";
import { describe, expect, it } from "vitest";
import {
  DEFAULT_EXPORT_METRICS,
  exportMetrics,
  mermaidName,
  svgName,
} from "../src/svgExport";

describe("Export as SVG (T-0056)", () => {
  it("suggests the diagram's name with .svg (D-82)", () => {
    expect(svgName("Orders.csd")).toBe("Orders.svg");
    expect(svgName("Orders.CSD")).toBe("Orders.svg");
    expect(svgName("notes")).toBe("notes.svg");
  });

  it("uses the canvas's metrics, else the defaults (D-80)", () => {
    const measured: TextMetrics = { ...DEFAULT_EXPORT_METRICS, charWidth: 7.2 };
    expect(exportMetrics([undefined, measured])).toBe(measured);
    expect(exportMetrics([undefined])).toBe(DEFAULT_EXPORT_METRICS);
    expect(exportMetrics([])).toBe(DEFAULT_EXPORT_METRICS);
  });

  it("suggests <name>.mmd for Mermaid (T-0115, D-198)", () => {
    expect(mermaidName("Orders.csd")).toBe("Orders.mmd");
    expect(mermaidName("notes")).toBe("notes.mmd");
  });
});
