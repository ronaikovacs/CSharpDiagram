// Selected element ids (boxes, members, edges, notes); kept across models while the ids exist.
import type { DiagramModel } from "@csd/contract";

/** All ids that can be selected in `model`. */
export function selectableIds(model: DiagramModel): Set<string> {
  const ids = new Set<string>();
  for (const box of model.boxes) {
    ids.add(box.id);
    for (const compartment of box.compartments) {
      for (const line of compartment.lines) {
        ids.add(line.id);
      }
    }
  }

  for (const edge of model.edges) {
    ids.add(edge.id);
  }

  for (const note of model.notes) {
    ids.add(note.id);
  }

  return ids;
}

/** The part of `selection` that still exists in `model`. */
export function keepExisting(selection: ReadonlySet<string>, model: DiagramModel): Set<string> {
  const ids = selectableIds(model);
  return new Set([...selection].filter((id) => ids.has(id)));
}

/** Click selection: replaces it, or toggles `id` when `additive` (Ctrl / Shift); `undefined` clears it. */
export function select(selection: ReadonlySet<string>, id: string | undefined, additive: boolean): Set<string> {
  if (id === undefined) {
    return additive ? new Set(selection) : new Set();
  }

  if (!additive) {
    return new Set([id]);
  }

  const next = new Set(selection);
  if (next.has(id)) {
    next.delete(id);
  } else {
    next.add(id);
  }

  return next;
}
