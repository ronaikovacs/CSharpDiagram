---
id: T-0068
type: task
phase: 99-maintenance
module: canvas
status: review
priority: medium
depends-on: [T-0067]
---

# T-0068: Straighten on double-click; colour submenu grid

## Description

Requested by the user on 2026-12-08, after trying T-0067:

1. Straightening should happen on double-click, not on box drag: a double-clicked line whose boxes overlap becomes straight; without overlap it is rerouted.
2. Box colours belong in one submenu, shown as a compact grid (about 2 × 4).

## Acceptance criteria

- [x] Spec: app-decisions *Route editing*, D-97 (rewritten), D-99.
- [x] Double-click on a line: straight `rerouteEdge` with overlap; otherwise `resetRoute` / `resetAnchor` for what is set. Box moves and end drags no longer straighten.
- [x] Box menu: one *Colour* entry opening a 4 × 2 swatch grid with the current colour marked; checked in the dev harness.
- [x] Tested in gestures, routeEditing and commands tests.
