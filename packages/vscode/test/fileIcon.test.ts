import { existsSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

const root = fileURLToPath(new URL("..", import.meta.url));

describe("the .csd file icon (T-0150)", () => {
  const manifest = JSON.parse(readFileSync(`${root}/package.json`, "utf8")) as {
    contributes: { languages: { id: string; icon?: { light: string; dark: string } }[] };
  };
  const icon = manifest.contributes.languages.find((l) => l.id === "csd")?.icon;

  it.each(["light", "dark"] as const)("exists for %s themes and is packaged", (theme) => {
    const path = icon?.[theme];
    expect(path).toBeDefined();
    expect(existsSync(`${root}/${path}`)).toBe(true);
    // .vscodeignore leaves out images/*.svg (the Marketplace icon's source), but not this folder.
    expect(path).toMatch(/^\.\/images\/file-icons\//);
  });
});
