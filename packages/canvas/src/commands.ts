// Context-menu entries per target (D-49) → edits, host messages, text prompts or local view actions.
import type { Access, CanvasEdit, TypeShape, CanvasMessage, DiagramModel, MemberEdgeKind, MemberSpecKind, Point } from "@csd/contract";
import type { HitTarget } from "./gestures.js";
import { kindsOf } from "./memberSpecForm.js";
import { canBeGeneric } from "./typeParameterForm.js";

export type MenuAction =
  | { kind: "edit"; edit: CanvasEdit }
  | { kind: "message"; message: CanvasMessage }
  | { kind: "prompt"; title: string; initial: string; edit: (text: string) => CanvasEdit }
  | { kind: "fit" }
  | { kind: "settings" }
  /** T-0087: the Add / Edit Member form for `box`; `member` edits an existing one, `preset` picks the kind of a new one. */
  | { kind: "memberForm"; box: string; member?: string; preset?: MemberSpecKind }
  /** D-183: the name popup for `renameType`. */
  | { kind: "rename"; box: string }
  /** T-0165: the type parameters popup. */
  | { kind: "typeParameters"; box: string };

/** One colour of a swatch grid (D-99). */
export interface Swatch {
  name: string;
  color: string | undefined;
  checked: boolean;
  action: MenuAction;
}

/** One line of a text submenu. */
export interface SubmenuItem {
  label: string;
  checked: boolean;
  action: MenuAction;
}

/** A plain entry, a submenu holding a grid of colour swatches (D-99), a text submenu, or a separator. */
export type MenuEntry = { label: string; action: MenuAction } | { label: string; swatches: Swatch[] } | { label: string; items: SubmenuItem[] } | "separator";

/** *Kind ▸* (D-103): kinds that keep the members. */
const SHAPES: readonly { shape: TypeShape; label: string }[] = [
  { shape: "class", label: "Class" },
  { shape: "abstractClass", label: "Abstract Class" },
  { shape: "staticClass", label: "Static Class" },
  { shape: "interface", label: "Interface" },
  { shape: "struct", label: "Struct" },
  { shape: "record", label: "Record" },
  { shape: "recordStruct", label: "Record Struct" },
];

const ACCESS: readonly Access[] = ["public", "private", "protected", "internal"];

/** *Accessibility ▸* (D-107): the four values; `protected internal` / `private protected` show as protected. */
function accessibility(element: string, current: Access): MenuEntry {
  const shown = current === "protectedInternal" || current === "privateProtected" ? "protected" : current;
  return {
    label: "Accessibility",
    items: ACCESS.map((access) => ({ label: title(access), checked: access === shown, action: { kind: "edit", edit: { kind: "setAccess", element, access } } })),
  };
}

/** A short fixed palette (D-49), shown as a 4 × 2 grid (D-99); `undefined` removes the colour. */
export const PALETTE: readonly { name: string; color: string | undefined }[] = [
  { name: "None", color: undefined },
  { name: "Blue", color: "aliceblue" },
  { name: "Green", color: "honeydew" },
  { name: "Yellow", color: "lemonchiffon" },
  { name: "Orange", color: "moccasin" },
  { name: "Red", color: "mistyrose" },
  { name: "Purple", color: "lavender" },
  { name: "Cyan", color: "lightcyan" },
];

const EDGE_KINDS: readonly MemberEdgeKind[] = ["association", "aggregation", "composition", "none"];

/** *Edit Member…* and *Delete Member* (D-149), for members the model gives a spec. */
function memberEntries(box: string, member: string): MenuEntry[] {
  return [
    { label: "Edit Member…", action: { kind: "memberForm", box, member } },
    { label: "Delete Member", action: { kind: "edit", edit: { kind: "deleteMember", member } } },
  ];
}

const title = (s: string) => s.charAt(0).toUpperCase() + s.slice(1);

/** The menu for a right-click on `target` (undefined = the background) at diagram point `at`. */
export function menuFor(model: DiagramModel, target: HitTarget | undefined, at: Point, selection: ReadonlySet<string> = new Set()): MenuEntry[] {
  const box = model.boxes.find((b) => b.id === target?.id);
  const edge = model.edges.find((e) => e.id === target?.id);
  const note = model.notes.find((n) => n.id === target?.id);
  const member = model.boxes.flatMap((b) => b.compartments.flatMap((c) => c.lines)).find((l) => l.id === target?.id);
  const memberBox = member === undefined ? undefined : model.boxes.find((b) => member.id.startsWith(`${b.id}::`));
  const addNote = (owner: string): MenuEntry => ({
    label: "Add Note…",
    action: { kind: "prompt", title: "Note text", initial: "", edit: (text) => ({ kind: "addNote", owner, text, x: at.x, y: at.y }) },
  });

  if (note !== undefined) {
    return [
      { label: "Edit Note…", action: { kind: "prompt", title: "Note text", initial: note.text, edit: (text) => ({ kind: "setNoteText", note: note.id, text }) } },
      { label: "Delete Note", action: { kind: "edit", edit: { kind: "deleteNote", note: note.id } } },
    ];
  }

  if (member !== undefined) {
    // D-90: a member listed because of NoEdge can be drawn as an edge again.
    const asEdge = member.noEdge
      ? EDGE_KINDS.filter((k) => k !== "none").map((k): MenuEntry => ({ label: `Show as ${title(k)}`, action: { kind: "edit", edit: { kind: "setEdgeKind", edge: member.id, edgeKind: k } } }))
      : [];
    return [
      { label: "Go to Code", action: { kind: "message", message: { type: "openAsCode", range: member.source } } },
      addNote(member.id),
      "separator",
      ...(member.spec !== undefined && memberBox !== undefined ? memberEntries(memberBox.id, member.id) : []),
      ...asEdge,
      ...(memberBox?.kind === "interface" || memberBox?.kind === "enum" ? [] : [accessibility(member.id, member.access)]),
      { label: "Hide Member", action: { kind: "edit", edit: { kind: "hide", element: member.id } } },
    ];
  }

  if (box !== undefined) {
    // D-89: the box's hidden members can be shown from the box itself (also from the background menu).
    const hiddenMembers = model.hidden.filter((h) => h.id.startsWith(`${box.id}::`));
    // T-0111: with two or more boxes selected (this one among them), they can be arranged together.
    const selectedBoxes = model.boxes.filter((b) => selection.has(b.id)).map((b) => b.id);
    const arrange: MenuEntry[] =
      selectedBoxes.length > 1 && selection.has(box.id) ? [{ label: "Arrange Selection", action: { kind: "edit", edit: { kind: "arrange", boxes: selectedBoxes } } }, "separator"] : [];
    return [
      ...arrange,
      { label: "Go to Code", action: { kind: "message", message: { type: "openAsCode", range: box.source } } },
      addNote(box.id),
      { label: "Rename…", action: { kind: "rename", box: box.id } },
      ...(canBeGeneric(box) ? [{ label: "Type Parameters…", action: { kind: "typeParameters", box: box.id } } satisfies MenuEntry] : []),
      ...(kindsOf(box).length > 0 ? [{ label: "Add Member…", action: { kind: "memberForm", box: box.id } } satisfies MenuEntry] : []),
      // T-0112: the types this one names but the file doesn't declare; the host looks for them in the workspace.
      ...(box.references !== undefined && box.references.length > 0 ? [{ label: "Add Referenced Type…", action: { kind: "message", message: { type: "pullIn", box: box.id } } } satisfies MenuEntry] : []),
      "separator",
      { label: box.collapsed ? "Expand" : "Collapse", action: { kind: "edit", edit: { kind: "setCollapsed", box: box.id, collapsed: !box.collapsed } } },
      ...(box.sized ? [{ label: "Reset Size", action: { kind: "edit", edit: { kind: "resetSize", box: box.id } } } satisfies MenuEntry] : []),
      {
        label: "Colour",
        swatches: PALETTE.map((p) => ({
          name: p.name,
          color: p.color,
          checked: box.fill?.toLowerCase() === p.color,
          action: { kind: "edit", edit: p.color === undefined ? { kind: "setColor", box: box.id } : { kind: "setColor", box: box.id, color: p.color } },
        })),
      },
      ...(box.shape === undefined
        ? []
        : [
            {
              label: "Kind",
              items: SHAPES.map((s) => ({ label: s.label, checked: s.shape === box.shape, action: { kind: "edit", edit: { kind: "setTypeKind", box: box.id, shape: s.shape } } })),
            } satisfies MenuEntry,
          ]),
      accessibility(box.id, box.access),
      "separator",
      ...hiddenMembers.map((hidden): MenuEntry => ({ label: `Show ${hidden.name}`, action: { kind: "edit", edit: { kind: "show", element: hidden.id } } })),
      { label: "Hide", action: { kind: "edit", edit: { kind: "hide", element: box.id } } },
      { label: "Delete Type", action: { kind: "edit", edit: { kind: "deleteType", box: box.id } } },
    ];
  }

  if (edge !== undefined) {
    const entries: MenuEntry[] = [];
    if (edge.route !== undefined) {
      entries.push({ label: "Reset Route", action: { kind: "edit", edit: { kind: "resetRoute", edge: edge.id } } });
    }

    if (edge.from.fixed) {
      entries.push({ label: "Reset Start", action: { kind: "edit", edit: { kind: "resetAnchor", edge: edge.id, end: "from" } } });
    }

    if (edge.to.fixed) {
      entries.push({ label: "Reset End", action: { kind: "edit", edit: { kind: "resetAnchor", edge: edge.id, end: "to" } } });
    }

    if (edge.member !== undefined) {
      const member = edge.member;
      if (entries.length > 0) {
        entries.push("separator");
      }

      for (const kind of EDGE_KINDS) {
        const current = kind === edge.kind;
        entries.push({ label: `${kind === "none" ? "No Edge" : title(kind)}${current ? " ✓" : ""}`, action: { kind: "edit", edit: { kind: "setEdgeKind", edge: edge.id, edgeKind: kind } } });
      }

      entries.push("separator");
      if (edge.spec !== undefined) {
        entries.push(...memberEntries(edge.source, member));
      }

      if (edge.access !== undefined && model.boxes.find((b) => b.id === edge.source)?.kind !== "interface") {
        entries.push(accessibility(member, edge.access));
      }

      entries.push({ label: "Hide Member", action: { kind: "edit", edit: { kind: "hide", element: member } } });
    }

    if (edge.kind === "generalization" || edge.kind === "realization") {
      if (entries.length > 0) {
        entries.push("separator");
      }

      entries.push({ label: "Remove Base Type", action: { kind: "edit", edit: { kind: "removeBaseType", edge: edge.id } } });
    }

    return entries;
  }

  return [
    addNote("file"),
    { label: "Fit to Window", action: { kind: "fit" } },
    ...(model.boxes.length > 1 ? [{ label: "Arrange All", action: { kind: "edit", edit: { kind: "arrange" } } } satisfies MenuEntry] : []),
    "separator",
    ...model.hidden.map((hidden): MenuEntry => ({ label: `Show ${hidden.name}`, action: { kind: "edit", edit: { kind: "show", element: hidden.id } } })),
    ...(model.hidden.length > 0 ? ["separator" as const] : []),
    { label: "Diagram Settings…", action: { kind: "settings" } },
    { label: "Open as Code", action: { kind: "message", message: { type: "openAsCode" } } },
    { label: "Export as SVG…", action: { kind: "message", message: { type: "export", format: "svg" } } },
    { label: "Export as Mermaid…", action: { kind: "message", message: { type: "export", format: "mermaid" } } },
  ];
}
