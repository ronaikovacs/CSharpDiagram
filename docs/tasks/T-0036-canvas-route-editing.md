---
id: T-0036
type: task
phase: 07-module-canvas
module: canvas
status: review
priority: high
depends-on: [T-0035]
---

# T-0036: Route editing gestures

## Description

`routeEditing.ts` and its gestures: move segment, move corner, insert step (Alt-drag / double-click-drag), straighten corner (double-click), drag the automatic tail → `rerouteEdge` with the edited polyline.

## Acceptance criteria

- [ ] Each operation keeps the polyline orthogonal and its ends on the boxes (Vitest).
- [ ] Each gesture ends in one `rerouteEdge` edit.

## Notes

## Result
