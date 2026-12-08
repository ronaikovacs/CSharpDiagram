---
id: T-0061
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: [T-0060]
---

# T-0061: Drag line ends without selecting; undo No Edge from the diagram

## Description

Reported by the user on 2026-12-08 while testing T-0060:

1. After *No Edge* on a member edge, the edge cannot be brought back from the diagram.
2. A line end can only be dragged after clicking the line first; it should drag at once.

## Acceptance criteria

- [x] `MemberLine.noEdge` marks members listed only because of `NoEdge`; their menu offers *Show as …*, and `setEdgeKind` accepts the member id (D-90; spec first).
- [x] Unselected edges have invisible end targets above the boxes (D-91).
- [x] Engine and canvas tests; all suites green.

## Notes

- Cause of 2: end handles were drawn only for the selected edge; elsewhere a press on a line end hits the box above it.
- Also fixes two docs that an earlier script wrote with a cp1252 ellipsis byte (99-maintenance.md, T-0060).
