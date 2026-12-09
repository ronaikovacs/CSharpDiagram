---
id: T-0076
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: review
priority: high
depends-on: [T-0069]
---

# T-0076: Engine: renameMember and setMultiplicity

## Description

`renameMember` changes the member's identifier (D-101) and rewrites the text of its `Label` to the new name (D-111; format 0.2 drops it, D-108). `setMultiplicity` rewrites the member's type: `1` → `T`, `0..1` → `T?`, `*` → `List<T>` or the existing collection (D-102). The model says whether a member line's multiplicity can be changed (not for dictionaries).

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Invalid or clashing names are rejected with `invalidEdit`.
- [x] Collection, nullable and array forms convert as specified; dictionary members are rejected.
- [x] The edit result lists the renamed ids (old → new) for the member and its line (D-107).
- [x] `setMultiplicity` removes multiplicity arguments of the kind attribute (D-108); arrays count as collections.
- [x] Primary-constructor parameters of records cannot be renamed here (rejected with `invalidEdit`); noted for later.
- [x] Golden edit tests.

## Notes

- `MemberHandlers`: rename rewrites the identifier and the `Label` text; `setMultiplicity` rewrites the type syntax and drops the kind attribute's multiplicity arguments (a bare `Association` goes).
- Collection and dictionary names moved to `Model.CollectionNames`, shared by Diagram and Editing (D-133).
- `setMultiplicity` only for fields and properties; a field declaring several variables shares its type (D-134).
- `Renames` lists the member, its edges and its notes, computed against the text before the edit (D-136). The host posts `renamed` before applying the edits, so it reaches the canvas before the new model.
- Other references in the file (e.g. `nameof`) are not renamed: a `.csd` has no bodies (D-135).
