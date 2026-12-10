// The palette bar's kinds and the addType edit they send (D-179). Pure: canvas.ts draws the bar and the name popup.
import type { CanvasEdit, DiagramModel, NewTypeShape, Point } from "@csd/contract";

export interface PaletteKind {
  shape: NewTypeShape;
  /** Tooltip and popup heading. */
  label: string;
  /** The default name before the number: `Class1`, `Interface1`, … */
  stem: string;
  /** The stereotype or letter drawn in the button's icon. */
  glyph: string;
  italic?: boolean;
  underline?: boolean;
}

export const PALETTE: readonly PaletteKind[] = [
  { shape: "class", label: "Class", stem: "Class", glyph: "C" },
  { shape: "abstractClass", label: "Abstract Class", stem: "AbstractClass", glyph: "A", italic: true },
  { shape: "staticClass", label: "Static Class", stem: "StaticClass", glyph: "S", underline: true },
  { shape: "interface", label: "Interface", stem: "Interface", glyph: "I" },
  { shape: "struct", label: "Struct", stem: "Struct", glyph: "St" },
  { shape: "record", label: "Record", stem: "Record", glyph: "R" },
  { shape: "recordStruct", label: "Record Struct", stem: "RecordStruct", glyph: "RS" },
  { shape: "enum", label: "Enum", stem: "Enum", glyph: "E" },
];

/** A type's simple name from its id (`Shop.Order`1` → `Order`, `Outer.Inner` → `Inner`). */
const simpleName = (id: string) => id.replace(/`\d+$/, "").replace(/^.*\./, "");

/** The kind's stem with the first number no type in the model (shown or hidden) uses as its name. */
export function defaultTypeName(model: DiagramModel, shape: NewTypeShape): string {
  const stem = PALETTE.find((k) => k.shape === shape)?.stem ?? "Type";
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
