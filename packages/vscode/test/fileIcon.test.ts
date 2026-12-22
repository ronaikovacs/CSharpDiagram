import { existsSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { PackageManager, listFiles } from "@vscode/vsce";
import { describe, expect, it } from "vitest";

const root = fileURLToPath(new URL("..", import.meta.url));

describe("the .csd file icon (T-0150)", () => {
  const manifest = JSON.parse(readFileSync(`${root}/package.json`, "utf8")) as {
    contributes: { languages: { id: string; icon?: { light: string; dark: string } }[] };
  };
  const icon = manifest.contributes.languages.find((l) => l.id === "csd")?.icon;

  it.each(["light", "dark"] as const)("exists for %s themes and is packaged", async (theme) => {
    const path = icon?.[theme];
    expect(path).toBeDefined();
    expect(existsSync(`${root}/${path}`)).toBe(true);
    // .vscodeignore leaves out some SVG files, so ask vsce what goes into the VSIX.
    expect(await listFiles({ cwd: root, packageManager: PackageManager.None })).toContain(path!.replace("./", ""));
  });
});
