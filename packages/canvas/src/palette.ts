// The palette bar's kinds and the addType edit they send (D-179, D-182). Pure: canvas.ts draws the bar and the name popup.
import type { CanvasEdit, DiagramModel, NewTypeShape, Point } from "@csd/contract";

export interface PaletteKind {
  shape: NewTypeShape;
  /** Button or list text (after "+ ") and popup heading. */
  label: string;
}

/** D-182: the most used kinds have their own buttons. */
export const PALETTE: readonly PaletteKind[] = [
  { shape: "class", label: "Class" },
  { shape: "interface", label: "Interface" },
  { shape: "enum", label: "Enum" },
];

/** D-182: the other kinds addType accepts, listed by the *+ Other* button. */
export const OTHER_KINDS: readonly PaletteKind[] = [
  { shape: "abstractClass", label: "Abstract Class" },
  { shape: "staticClass", label: "Static Class" },
  { shape: "struct", label: "Struct" },
  { shape: "record", label: "Record" },
  { shape: "recordStruct", label: "Record Struct" },
];

/** Every kind the palette offers, by shape. */
export const kindOf = (shape: NewTypeShape | undefined): PaletteKind | undefined => [...PALETTE, ...OTHER_KINDS].find((k) => k.shape === shape);

/** A type's simple name from its id (`Shop.Order`1` → `Order`, `Outer.Inner` → `Inner`). */
const simpleName = (id: string) => id.replace(/`\d+$/, "").replace(/^.*\./, "");

/** The kind's label without spaces and the first number (`Class1`, `AbstractClass1`, …) no type in the model (shown or hidden) uses as its name. */
export function defaultTypeName(model: DiagramModel, shape: NewTypeShape): string {
  const stem = kindOf(shape)?.label.replace(/ /g, "") ?? "Type";
  const taken = new Set([...model.boxes.map((b) => simpleName(b.id)), ...model.hidden.filter((h) => !h.id.includes("::")).map((h) => simpleName(h.id))]);
  let i = 1;
  while (taken.has(`${stem}${i}`)) {
    i++;
  }

  return `${stem}${i}`;
}

/** The popup's message for a name the engine would refuse for sure, or undefined (keywords and clashes are the engine's call). */
export function typeNameProblem(name: string): string | undefined {
  const trimmed = name.trim();
  if (trimmed === "") {
    return "Enter a name.";
  }

  // Unicode letters as C# allows them (`Ügyfél`); the engine checks the rest.
  return /^[\p{L}_][\p{L}\p{Mn}\p{Mc}\p{Nd}\p{Pc}]*$/u.test(trimmed) ? undefined : `'${trimmed}' is not a valid name.`;
}

/** `addType` at the clicked point (diagram coordinates, rounded; the engine snaps them to the grid). */
export function addTypeEdit(shape: NewTypeShape, name: string, at: Point): CanvasEdit {
  return { kind: "addType", shape, name: name.trim(), x: Math.round(at.x), y: Math.round(at.y) };
}
