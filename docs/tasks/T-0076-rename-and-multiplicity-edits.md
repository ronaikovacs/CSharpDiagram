---
id: T-0076
type: task
phase: 11-diagram-authoring
module: editing, diagram
status: todo
priority: high
depends-on: [T-0069]
---

# T-0076: Engine: renameMember and setMultiplicity

## Description

`renameMember` changes the member's identifier (D-101) and removes the text argument of its `Label` (D-108). `setMultiplicity` rewrites the member's type: `1` → `T`, `0..1` → `T?`, `*` → `List<T>` or the existing collection (D-102). The model says whether a member line's multiplicity can be changed (not for dictionaries).

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Invalid or clashing names are rejected with `invalidEdit`.
- [ ] Collection, nullable and array forms convert as specified; dictionary members are rejected.
- [ ] The edit result lists the renamed ids (old → new) for the member and its line (D-107).
- [ ] `setMultiplicity` removes multiplicity arguments of the kind attribute (D-108); arrays count as collections.
- [ ] Primary-constructor parameters of records cannot be renamed here (rejected with `invalidEdit`); noted for later.
- [ ] Golden edit tests.
