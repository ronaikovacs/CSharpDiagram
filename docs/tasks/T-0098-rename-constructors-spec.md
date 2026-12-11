---
id: T-0098
type: task
phase: 14-renaming-and-constructors
module: contracts
status: review
priority: high
depends-on: []
---

# T-0098: Spec and contract: renameType, constructor specs, association arrow, multiplicity 1

## Description

Spec first for phase 14: diagram-contract (edit `renameType`, `MemberSpecKind` `constructor`, association marker), csd-syntax (multiplicity 1 not shown), app-decisions; C# contract records and regenerated TS types.

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Specs and contract changed as in the phase outline (D-183 to D-186).
- [x] `npm run generate:contract` output committed; golden-case check excludes `renameType` until T-0099 adds its case.

## Notes

- diagram-contract: association marker (4.2); `MemberSpecKind` `constructor` and the spec comments (4.1); `renameType` in 5.1 and its rule in 5.2; `addMember` / `editMember` rules for constructors (static constructors keep no spec); `renamed` covers `renameType`.
- csd-syntax: a derived multiplicity `1` is not shown (4.3, 5.1), an explicit 0.1 override is shown as written; the association arrow head (5.1).
- app-decisions: a row "Types and members from the diagram" (palette, rename, member form, Delete key).
- Contract: `RenameTypeEdit`, `MemberSpecKind.Constructor`; generated TS regenerated. The canvas' `KIND_LABELS` gets *Constructor* (the form itself is T-0102).
