---
id: T-0078
type: task
phase: 11-diagram-authoring
module: diagram
status: review
priority: medium
depends-on: [T-0069]
---

# T-0078: Diagram: nesting and inheritance lines follow their types

## Description

`NoEdge` on a nested type no longer hides the nesting line and gives a warning (D-105). Check that generalization and realization lines are hidden only when a type at either end is hidden, and that no menu offers to hide them.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Warning code added to the diagnostics table; fixtures updated.
- [x] Tests for nested `NoEdge` and for hidden-end cases.

## Notes

- `EdgeDeriver`: `NoEdge` on a nested type gives CSD0105 and no longer drops the nesting edge; the nested box then shows its short name.
- Generalization and realization lines were already hidden only with an end type; a test pins it. They and nesting lines carry no `member`, so no menu offers *No Edge* or *Hide Member* for them.
- The AbstractFactory fixture has no nested `NoEdge`, so its golden files are unchanged.
