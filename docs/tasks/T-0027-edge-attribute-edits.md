---
id: T-0027
type: task
phase: 05-module-editing
module: editing
status: review
priority: high
depends-on: [T-0025]
---

# T-0027: Anchors, labels, edge kinds, reset route; type-level forms

## Description

Handlers `setAnchor`, `resetAnchor`, `moveLabel` (offset from the edge midpoint), `setEdgeKind` (association removes `Aggregation`/`Composition`, `none` writes `NoEdge`, keeps multiplicity arguments), `resetRoute`. Member and nesting edges write on the member / nested type; type-level edges write `From<T>`/`Draw<T>` or the string form per `EditSettings.TypeLevelEdgeForm`, on the owning type.

## Acceptance criteria

- [x] Each handler has tests for member, nesting and type-level edges where it applies; edits that do not apply (e.g. `moveLabel` on a generalization) give `invalidEdit`.
- [x] Type-level edges use the generic or string form as set; an existing form is replaced in place.

## Notes

Decision D-41.

## Result

`EdgeTarget`, `EdgeHandlers`, `AttributeWriter.Rename`; tests in `EdgeEditTests.cs`.

Review fixes: generic targets compare type arguments (D-41 amended); `setEdgeKind none/association` per D-42; `Rename` keeps a `Csd.` qualifier.
Follow-ups (non-blocking, not done): the string form rewrites `nameof(T)` to `"T"`; `moveLabel` writes the shown role-name text into `Label`.
