// Text metrics measured with the real font (diagram-contract 8).
import type { TextMetrics } from "@csd/contract";
import { DEFAULT_METRICS } from "./render.js";

/** Measures `charWidth` of the monospace font with a 2D canvas; the other values are the defaults (or `base`). */
export function measureMetrics(document: Document, base: TextMetrics = DEFAULT_METRICS): TextMetrics {
  const context = document.createElement("canvas").getContext("2d");
  if (context === null) {
    return base;
  }

  context.font = `${base.fontSize}px ${base.fontFamily}`;
  const sample = "M".repeat(100);
  const width = context.measureText(sample).width / sample.length;
  return Number.isFinite(width) && width > 0 ? { ...base, charWidth: Math.round(width * 1000) / 1000 } : base;
}
