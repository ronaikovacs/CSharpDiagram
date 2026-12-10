// The Delete key (D-176): one batch that removes every deletable selected item.
import type { CanvasEdit, DiagramModel } from "@csd/contract";

/**
 * The edit for deleting `selected`, or undefined if nothing selected can be deleted.
 * Deletable: notes, members and member edges with a spec, boxes, generalization / realization edges. Items that go with a
 * deleted box (its members, notes, nested boxes, its own base edges and the ones pointing at it) are skipped, as are
 * items that cannot be deleted. Order: notes (last index first, as ids are indices), members, bases, types.
 */
export function deletionFor(model: DiagramModel, selected: ReadonlySet<string>): CanvasEdit | undefined {
  // Selected boxes, and the boxes nested in them: a nested type's id is its container's id, a dot and its name. A namespace
  // cannot share its full name with a type (CS0101), so the prefix never takes a namespace's types for nested ones.
  const roots = model.boxes.filter((b) => selected.has(b.id)).map((b) => b.id);
  const inRoot = (id: string) => roots.some((root) => id.startsWith(`${root}.`));
  const boxes = new Set(model.boxes.map((b) => b.id).filter((id) => roots.includes(id) || inRoot(id)));

  const memberBox = new Map<string, string>(model.boxes.flatMap((b) => b.compartments.flatMap((c) => c.lines.map((l): [string, string] => [l.id, b.id]))));
  for (const edge of model.edges) {
    if (edge.member !== undefined) {
      memberBox.set(edge.member, edge.source);
    }
  }

  const members = new Set<string>();
  for (const line of model.boxes.flatMap((b) => b.compartments.flatMap((c) => c.lines))) {
    if (selected.has(line.id) && line.spec !== undefined && !boxes.has(memberBox.get(line.id)!)) {
      members.add(line.id);
    }
  }

  const bases: string[] = [];
  for (const edge of model.edges) {
    if (!selected.has(edge.id) || boxes.has(edge.source)) {
      continue;
    }

    if (edge.member !== undefined && edge.spec !== undefined) {
      members.add(edge.member);
    } else if ((edge.kind === "generalization" || edge.kind === "realization") && !boxes.has(edge.target)) {
      bases.push(edge.id);
    }
  }

  const gone = (owner: string) => boxes.has(owner) || members.has(owner) || boxes.has(memberBox.get(owner) ?? "");
  const index = (id: string) => Number(id.slice(id.lastIndexOf("#") + 1));
  const notes = model.notes
    .filter((n) => selected.has(n.id) && !gone(n.owner))
    .map((n) => n.id)
    .sort((a, b) => index(b) - index(a));

  const edits: CanvasEdit[] = [
    ...notes.map((note): CanvasEdit => ({ kind: "deleteNote", note })),
    ...[...members].map((member): CanvasEdit => ({ kind: "deleteMember", member })),
    ...bases.map((edge): CanvasEdit => ({ kind: "removeBaseType", edge })),
    ...roots.filter((id) => !inRoot(id)).map((box): CanvasEdit => ({ kind: "deleteType", box })),
  ];
  return edits.length === 0 ? undefined : edits.length === 1 ? edits[0] : { kind: "batch", edits };
}
