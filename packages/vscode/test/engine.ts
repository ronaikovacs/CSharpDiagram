// Test helper: the published engine (D-60), built on demand, and the AbstractFactory fixture.
import { execFileSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import type { TextMetrics } from "@csd/contract";

const root = (p: string) => fileURLToPath(new URL(`../../../${p}`, import.meta.url));

export const engineDll = fileURLToPath(new URL("../engine/Csd.Engine.dll", import.meta.url));
export const fixtureText = readFileSync(root("tests/fixtures/AbstractFactory.csd"), "utf8");
export const goldenModel = JSON.parse(readFileSync(root("tests/fixtures/AbstractFactory.model.json"), "utf8")) as unknown;

export const metrics: TextMetrics = { fontFamily: "Consolas, 'Cascadia Mono', monospace", fontSize: 11, charWidth: 6.05, lineHeight: 16, padding: 8 };

/** Publishes the engine if `engine/` is missing (the extension build does not, D-60). */
export function ensureEngine(): void {
  if (!existsSync(engineDll)) {
    execFileSync("dotnet", ["publish", root("src/Csd.Engine/Csd.Engine.csproj"), "-c", "Release", "-o", fileURLToPath(new URL("../engine", import.meta.url)), "--nologo"], {
      stdio: "inherit",
    });
  }
}
