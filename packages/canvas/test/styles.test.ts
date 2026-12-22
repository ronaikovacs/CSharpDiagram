import { describe, expect, it } from "vitest";
import { CANVAS_CSS } from "../src/styles.js";

type Rgb = [number, number, number];
const rgb = (hex: string): Rgb => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16)) as Rgb;
const luminance = (c: Rgb): number => {
  const [r, g, b] = c.map((v) => (v / 255 <= 0.03928 ? v / 255 / 12.92 : ((v / 255 + 0.055) / 1.055) ** 2.4)) as Rgb;
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};
const contrast = (a: Rgb, b: Rgb): number => {
  const [x, y] = [luminance(a), luminance(b)];
  return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05);
};

describe("line colour (B-0003)", () => {
  const mixes = [...CANVAS_CSS.matchAll(/--csd-line: color-mix\(in srgb, var\(--csd-fg\) (\d+)%, var\(--csd-bg\)\);/g)].map((m) => Number(m[1]) / 100);

  it("is mixed from text and background (dark only changes those two), and the contrast border in high contrast", () => {
    expect(mixes).toHaveLength(1);
    expect(CANVAS_CSS).toContain("--csd-line: var(--vscode-contrastBorder, #ffffff);");
  });

  it("keeps separators dark on the pastel user colours", () => {
    const stroke = /\.csd-filled \.csd-separator \{ stroke: (#[0-9a-f]{6}); \}/.exec(CANVAS_CSS)![1]!;
    expect(contrast(rgb(stroke), rgb("#f0f8ff"))).toBeGreaterThanOrEqual(3);
  });

  it.each([
    ["Visual Studio dark", "#fafafa", "#282828", "#282828"],
    ["Visual Studio light", "#1e1e1e", "#f9f9f9", "#f5f5f5"],
    ["VS Code Dark Modern", "#cccccc", "#1f1f1f", "#202020"],
    ["VS Code Light Modern", "#3b3b3b", "#ffffff", "#f8f8f8"],
  ])("has a contrast of 3:1 or more in %s", (_, text, background, box) => {
    for (const mix of mixes) {
      const line = rgb(text).map((v, i) => v * mix + rgb(background)[i]! * (1 - mix)) as Rgb;
      expect(contrast(line, rgb(background))).toBeGreaterThanOrEqual(3);
      expect(contrast(line, rgb(box))).toBeGreaterThanOrEqual(3);
    }
  });
});
