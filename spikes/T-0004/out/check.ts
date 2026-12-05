import type { CanvasEdit, Edge, HostToCanvas, TypeKind } from "./contract.js";
export const edge: Edge = {"id":"composition:A::b","kind":"composition","source":"A","target":"B","points":[{"x":0,"y":0},{"x":0,"y":40}],"routed":1,"from":{"side":"top","position":0.5,"fixed":true},"to":{"side":"bottom","position":0.5,"fixed":false},"labels":[{"role":"roleName","text":"b","position":{"x":3,"y":20},"anchor":"start","underline":false,"moved":false}],"member":"A::b"};
export const batch: CanvasEdit = {"kind":"batch","edits":[{"kind":"moveBox","box":"A","x":10,"y":20},{"kind":"setColor","box":"A"},{"kind":"setAnchor","edge":"e","end":"from","side":"left","position":0.25}]};
export const msg: HostToCanvas = {"type":"select","id":"A"};
export const tk: TypeKind = "recordStruct";
// Narrowing on the discriminator works:
export function boxOf(e: CanvasEdit): string | undefined {
  switch (e.kind) {
    case "moveBox": case "setColor": return e.box;
    case "batch": return e.edits.length > 0 ? boxOf(e.edits[0]!) : undefined;
    default: return undefined;
  }
}
// @ts-expect-error null is not allowed for an optional property (exactOptionalPropertyTypes)
export const bad: CanvasEdit = { kind: "setColor", box: "A", color: undefined };