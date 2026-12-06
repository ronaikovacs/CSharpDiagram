// The AbstractFactory engine model (tests/fixtures), shared by the canvas tests.
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import type { DiagramModel, RenderResult } from "@csd/contract";

const path = fileURLToPath(new URL("../../../tests/fixtures/AbstractFactory.engine.model.json", import.meta.url));

export function abstractFactory(): DiagramModel {
  const result = JSON.parse(readFileSync(path, "utf8")) as RenderResult;
  if (result.model === undefined) {
    throw new Error("The fixture has no model.");
  }

  return result.model;
}

export const NS = "Examples.AbstractFactory.";
