// Lines drawn from the connector handle (T-0088, D-150–D-152): which kinds the two boxes allow, and the edit each sends.
import type { Box, CanvasEdit, DiagramModel, MemberEdgeKind, Multiplicity, Point } from "@csd/contract";
import { kindsOf } from "./memberSpecForm.js";

export type ConnectKind = "association" | "aggregation" | "composition" | "generalization" | "realization";

export const CONNECT_LABELS: Readonly<Record<ConnectKind, string>> = {
  association: "Association",
  aggregation: "Aggregation",
  composition: "Composition",
  generalization: "Inheritance",
  realization: "Implements",
};

/** The topmost box containing `point` (boxes are drawn in model order). */
export function boxAt(model: DiagramModel, point: Point): Box | undefined {
  return [...model.boxes].reverse().find((b) => point.x >= b.bounds.x && point.x <= b.bounds.x + b.bounds.width && point.y >= b.bounds.y && point.y <= b.bounds.y + b.bounds.height);
}

/** True if a connector handle is drawn on `box`: something can start there. */
export function canConnectFrom(box: Box): boolean {
  return box.kind !== "enum" && box.kind !== "delegate";
}

const isClass = (box: Box) => box.kind === "class" || box.kind === "record";
const isStruct = (box: Box) => box.kind === "struct" || box.kind === "recordStruct";
const inheritable = (box: Box) => box.kind !== "enum" && box.kind !== "delegate" && box.shape !== "staticClass";

/** The kinds valid from `source` to `target` (D-150), in menu order; a self-line can only be an association kind. */
export function connectOptions(model: DiagramModel, source: Box, target: Box): ConnectKind[] {
  const kinds: ConnectKind[] = [];
  const memberKinds = kindsOf(source);
  // A static class cannot be a member's type.
  if ((memberKinds.includes("property") || memberKinds.includes("field")) && target.shape !== "staticClass") {
    kinds.push("association", "aggregation", "composition");
  }

  if (source.id === target.id || !inheritable(source) || !inheritable(target) || isStruct(target)) {
    return kinds;
  }

  const bases = model.edges.filter((e) => e.source === source.id && (e.kind === "generalization" || e.kind === "realization"));
  if (bases.some((e) => e.target === target.id) || derivesFrom(model, target.id, source.id)) {
    return kinds;
  }

  if (isClass(target)) {
    // D-152: a class base only on a class or record without one.
    const hasClassBase = bases.some((e) => e.kind === "generalization" && model.boxes.find((b) => b.id === e.target)?.kind !== "interface");
    if (isClass(source) && !hasClassBase) {
      kinds.push("generalization");
    }
  } else if (target.kind === "interface") {
    kinds.push(source.kind === "interface" ? "generalization" : "realization");
  }

  return kinds;
}

/** True if `from` reaches `to` through the base-type lines on the diagram (adding `to → from` would make a cycle). */
function derivesFrom(model: DiagramModel, from: string, to: string): boolean {
  const seen = new Set<string>();
  const walk = (id: string): boolean => {
    if (id === to) {
      return true;
    }

    if (seen.has(id)) {
      return false;
    }

    seen.add(id);
    return model.edges.some((e) => e.source === id && (e.kind === "generalization" || e.kind === "realization") && walk(e.target));
  };
  return walk(from);
}

/** The type name of `box`: its header name without a visibility symbol, with the type parameters also when a template box shows them. */
export function typeNameOf(box: Box): string {
  const parameters = box.template === undefined ? undefined : box.typeParameters?.map((p) => p.name).join(", ");
  return box.header.name.replace(/^[+\-#~] /, "") + (parameters === undefined ? "" : `<${parameters}>`);
}

/** The id's container (namespace or containing type), e.g. `Shop.Data` for `Shop.Data.Line`. */
const containerOf = (id: string) => id.slice(0, Math.max(0, id.lastIndexOf(".")));

/**
 * The type to write in `source` for `target`: the bare name when both sit in the same namespace or type, else the name qualified
 * from the box id (arity markers removed, type parameters under their own names), so it resolves without a using.
 */
export function typeReference(source: Box, target: Box): string {
  const shown = typeNameOf(target);
  if (containerOf(source.id) === containerOf(target.id) || !target.id.includes(".")) {
    return shown;
  }

  const generic = shown.indexOf("<");
  return target.id.replace(/`\d+/g, "") + (generic < 0 ? "" : shown.slice(generic));
}

/** D-151: the target's name (without type arguments), made unique among the source's members and not the source's own name. */
export function defaultMemberName(model: DiagramModel, source: Box, target: Box): string {
  const base = typeNameOf(target).replace(/<.*$/, "").replace(/^.*\./, "");
  const taken = new Set<string>([
    typeNameOf(source).replace(/<.*$/, "").replace(/^.*\./, ""),
    ...source.compartments.flatMap((c) => c.lines).map((l) => memberName(l.id)),
    ...model.edges.filter((e) => e.member?.startsWith(`${source.id}::`) === true).map((e) => memberName(e.member!)),
    ...model.hidden.filter((h) => h.id.startsWith(`${source.id}::`)).map((h) => memberName(h.id)),
  ]);
  if (!taken.has(base)) {
    return base;
  }

  let i = 2;
  while (taken.has(`${base}${i}`)) {
    i++;
  }

  return `${base}${i}`;
}

function memberName(id: string): string {
  const name = id.slice(id.indexOf("::") + 2);
  const paren = name.indexOf("(");
  return paren < 0 ? name : name.slice(0, paren);
}

/** One `addMember` (D-151): a public property `{ get; set; }` of the target's type, with the edge kind. */
export function associationEdit(source: Box, target: Box, kind: MemberEdgeKind, name: string, multiplicity: Multiplicity): CanvasEdit {
  return {
    kind: "addMember",
    box: source.id,
    member: {
      kind: "property",
      name: name.trim(),
      access: "public",
      type: typeReference(source, target),
      ...(multiplicity === "one" ? {} : { multiplicity }),
      ...(source.shape === "staticClass" ? { isStatic: true } : {}),
      accessors: "getSet",
    },
    edgeKind: kind,
  };
}

/** The edit for an inheritance kind: the target goes into the source's base list. */
export function baseTypeEdit(source: Box, target: Box): CanvasEdit {
  return { kind: "addBaseType", box: source.id, base: target.id };
}
