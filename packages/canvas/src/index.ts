// Placeholder. Module 07 (Canvas) implements rendering and gestures (docs/plan/07-module-canvas.md).
import { ProtocolVersion } from "@csd/contract";

/** Returns the contract version this canvas build speaks. */
export function canvasProtocolVersion(): string {
  return ProtocolVersion.current;
}
