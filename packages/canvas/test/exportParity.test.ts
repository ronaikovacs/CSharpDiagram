// The engine's SVG export (Csd.Core.Export, D-79) draws what the canvas draws: same shapes, text and positions.
// Compares the canvas markup with the export golden file of the same fixture model.
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import { DEFAULT_METRICS, renderModel } from "../src/render";
import { toMarkup } from "../src/svg";
import { abstractFactory } from "./fixture";

const golden = fileURLToPath(new URL("../../../tests/fixtures/export/AbstractFactory.svg", import.meta.url));

const DRAWN = new Set(["path", "rect", "line", "circle", "text"]);

function decode(value: string): string {
  return value.replace(/&lt;/g, "<").replace(/&gt;/g, ">").replace(/&quot;/g, '"').replace(/&amp;/g, "&");
}

/** The drawn elements of the content group as canonical strings: tag, sorted attributes (no data-*), own text. */
function drawn(markup: string): string[] {
  const content = markup.slice(markup.indexOf('class="csd-content"'));
  const elements: string[] = [];
  for (const match of content.matchAll(/<(\w+)([^>]*?)\s*(\/?)>([^<]*)/g)) {
    const [, tag, attrText, , text] = match;
    if (!DRAWN.has(tag!)) {
      continue;
    }

    const attrs = [...attrText!.matchAll(/([\w:-]+)="([^"]*)"/g)]
      .map(([, k, v]) => [k!, decode(v!)] as const)
      .filter(([k]) => !k.startsWith("data-"));
    const cls = attrs.find(([k]) => k === "class")?.[1] ?? "";
    if (cls.includes("csd-hit") || cls.includes("csd-handle")) {
      continue;
    }

    const own = tag === "text" ? decode(text!) : "";
    elements.push(`${tag} ${attrs.map(([k, v]) => `${k}=${v}`).sort().join(" ")} ${own}`);
  }

  return elements;
}

describe("export parity", () => {
  it("the export golden file draws exactly what the canvas draws", () => {
    const canvas = drawn(toMarkup(renderModel(abstractFactory(), { metrics: DEFAULT_METRICS })));
    const exported = drawn(readFileSync(golden, "utf8"));

    expect(canvas.length).toBeGreaterThan(50);
    expect(exported).toEqual(canvas);
  });
});
