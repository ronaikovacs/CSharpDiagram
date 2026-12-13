// Pure helpers of Export as SVG (T-0056); no `vscode` import (D-53).
import type { TextMetrics } from "@csd/contract";

/** The defaults of diagram-contract 8, for an export when no canvas has reported its metrics (D-80). */
export const DEFAULT_EXPORT_METRICS: TextMetrics = {
  fontFamily: "Consolas, 'Cascadia Mono', monospace",
  fontSize: 11,
  charWidth: 6.05,
  lineHeight: 16,
  padding: 8,
};

/** The suggested file name: the diagram's name with `.svg` (D-82). */
export function svgName(csdName: string): string {
  return csdName.replace(/\.csd$/i, "") + ".svg";
}

/** The suggested Mermaid file name: the diagram's name with `.mmd` (D-198). */
export function mermaidName(csdName: string): string {
  return csdName.replace(/\.csd$/i, "") + ".mmd";
}

/** The metrics of the first canvas that reported some, else the defaults (D-80). */
export function exportMetrics(
  reported: readonly (TextMetrics | undefined)[],
): TextMetrics {
  return reported.find((m) => m !== undefined) ?? DEFAULT_EXPORT_METRICS;
}
