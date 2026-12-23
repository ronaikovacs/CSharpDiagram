import { describe, expect, it } from "vitest";
import type { CanvasEdit } from "../src/index";

// Exhaustive switch: if a kind is added to the C# union and the generated file is regenerated, the
// `never` assignment fails to compile until the new kind is handled here.
function describeEdit(edit: CanvasEdit): string {
  switch (edit.kind) {
    case "moveBox":
      return `move ${edit.box} to ${edit.x},${edit.y}`;
    case "resizeBox":
      return `resize ${edit.box} to ${edit.width}x${edit.height}`;
    case "resetSize":
      return `reset size of ${edit.box}`;
    case "setCollapsed":
      return `${edit.collapsed ? "collapse" : "expand"} ${edit.box}`;
    case "setColor":
      return edit.color === undefined ? `remove colour of ${edit.box}` : `colour ${edit.box} ${edit.color}`;
    case "rerouteEdge":
      return `reroute ${edit.edge} through ${edit.points.length} points`;
    case "resetRoute":
      return `reset route of ${edit.edge}`;
    case "setAnchor":
      return `anchor ${edit.end} of ${edit.edge} at ${edit.side} ${edit.position}`;
    case "resetAnchor":
      return `reset ${edit.end} anchor of ${edit.edge}`;
    case "moveLabel":
      return `move label of ${edit.edge} to ${edit.x},${edit.y}`;
    case "setEdgeKind":
      return `make ${edit.edge} ${edit.edgeKind}`;
    case "addNote":
      return `add note to ${edit.owner}: ${edit.text}`;
    case "moveNote":
      return `move ${edit.note} to ${edit.x},${edit.y}`;
    case "setNoteText":
      return `set ${edit.note} text to ${edit.text}`;
    case "deleteNote":
      return `delete ${edit.note}`;
    case "hide":
      return `hide ${edit.element}`;
    case "show":
      return `show ${edit.element}`;
    case "setTitle":
      return `title ${edit.title ?? "(none)"}`;
    case "setTemplateBoxes":
      return `template boxes ${edit.shown ? "on" : "off"}`;
    case "setMemberStyle":
      return `member style ${edit.style}`;
    case "setDependencies":
      return `dependencies ${edit.sources.join("|")}`;
    case "setScope":
      return `scope +${edit.include.join(",")} -${edit.exclude.join(",")}`;
    case "renameMember":
      return `rename ${edit.member} to ${edit.name}`;
    case "setMultiplicity":
      return `multiplicity of ${edit.member}: ${edit.multiplicity}`;
    case "setQualifier":
      return `qualifiers of ${edit.member}: ${edit.qualifiers.map((q) => `${q.name ?? "?"} ${q.type}`).join(", ")}`;
    case "setAccess":
      return `access of ${edit.element}: ${edit.access}`;
    case "setTypeKind":
      return `kind of ${edit.box}: ${edit.shape}`;
    case "addMember":
      return `add ${edit.member.kind} ${edit.member.name} to ${edit.box}`;
    case "editMember":
      return `edit ${edit.member} as ${edit.spec.kind} ${edit.spec.name}`;
    case "deleteMember":
      return `delete ${edit.member}`;
    case "addBaseType":
      return `${edit.box} derives from ${edit.base}`;
    case "removeBaseType":
      return `remove base of ${edit.edge}`;
    case "addType":
      return `add ${edit.shape} ${edit.name} at ${edit.x},${edit.y}`;
    case "deleteType":
      return `delete ${edit.box}`;
    case "setTypeParameters":
      return `type parameters of ${edit.box}: ${edit.parameters.map((p) => p.name).join(", ")}`;
    case "renameType":
      return `rename ${edit.box} to ${edit.name}`;
    case "arrange":
      return `arrange ${edit.boxes?.join(", ") ?? "all"}`;
    case "batch":
      return edit.edits.map(describeEdit).join("; ");
    default: {
      const unhandled: never = edit;
      return unhandled;
    }
  }
}

describe("CanvasEdit", () => {
  it("narrows on kind, including nested batches", () => {
    const edit: CanvasEdit = {
      kind: "batch",
      edits: [
        { kind: "moveBox", box: "A", x: 1, y: 2 },
        { kind: "setColor", box: "A" },
        { kind: "batch", edits: [{ kind: "setAnchor", edge: "e", end: "to", side: "left", position: 0.5 }] },
      ],
    };

    expect(describeEdit(edit)).toBe("move A to 1,2; remove colour of A; anchor to of e at left 0.5");
  });

  it("reads JSON written by the engine", () => {
    // Same JSON as CanvasEditTests.Cases on the C# side.
    const edit = JSON.parse('{"kind":"setEdgeKind","edge":"e","edgeKind":"none"}') as CanvasEdit;

    expect(describeEdit(edit)).toBe("make e none");
  });
});
