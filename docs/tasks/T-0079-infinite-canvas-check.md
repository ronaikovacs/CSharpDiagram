---
id: T-0079
type: chore
phase: 11-diagram-authoring
module: canvas
status: review
priority: low
depends-on: []
---

# T-0079: Canvas: the canvas feels infinite

## Description

Check that panning, zooming and dragging boxes are never stopped at an edge, with and without `Canvas(…)` (D-106). Fix anything that clamps.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Boxes can be dragged and the view panned past the current diagram bounds in all directions.
- [x] Result recorded here; fixes tested.

## Result

- Nothing clamps: the SVG fills the pane and the view is a transform; pan has no limit; zoom stays between 0.1 and 4 (intended). Dragging a box past the top-left edge sends a negative `moveBox` (checked in the dev harness).
- The engine writes negative and far-out positions and notes as they are, with or without `Canvas(…)` (`BoxEditTests.TheCanvasHasNoEdge…`). `Canvas(…)` only widens the exported view box.
- No code change needed.
