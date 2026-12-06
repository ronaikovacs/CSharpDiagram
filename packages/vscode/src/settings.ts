// `csd.*` settings → EditSettings of `diagram/edit` (diagram-contract 6.2). Pure; extension.ts passes the configuration in.
import type { EditSettings } from "@csd/contract";

export const DEFAULTS = { jogThreshold: 4, minStub: 10 } as const;

/**
 * `get(key)` reads `csd.<key>`; `changed(key)` says whether the user set it anywhere. `routes.jogThreshold` defaults to the
 * grid size when a grid is set and the user did not change it (phase 08 outline).
 */
export function readEditSettings(get: (key: string) => unknown, changed: (key: string) => boolean): EditSettings {
  const grid = positive(get("grid"));
  const jogThreshold = grid !== undefined && !changed("routes.jogThreshold") ? grid : (nonNegative(get("routes.jogThreshold")) ?? DEFAULTS.jogThreshold);
  return {
    typeLevelEdgeForm: get("typeLevelEdgeForm") === "string" ? "string" : "generic",
    jogThreshold,
    minStub: nonNegative(get("routes.minStub")) ?? DEFAULTS.minStub,
    ...(grid !== undefined ? { grid } : {}),
  };
}

function nonNegative(value: unknown): number | undefined {
  return typeof value === "number" && Number.isFinite(value) && value >= 0 ? value : undefined;
}

function positive(value: unknown): number | undefined {
  const n = nonNegative(value);
  return n !== undefined && n > 0 ? n : undefined;
}
