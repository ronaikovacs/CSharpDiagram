---
id: T-0079
type: chore
phase: 11-diagram-authoring
module: canvas
status: todo
priority: low
depends-on: []
---

# T-0079: Canvas: the canvas feels infinite

## Description

Check that panning, zooming and dragging boxes are never stopped at an edge, with and without `Canvas(…)` (D-106). Fix anything that clamps.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Boxes can be dragged and the view panned past the current diagram bounds in all directions.
- [ ] Result recorded here; fixes tested.
