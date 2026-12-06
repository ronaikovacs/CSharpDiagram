---
id: T-0028
type: task
phase: 05-module-editing
module: editing
status: todo
priority: high
depends-on: [T-0027]
---

# T-0028: Route canonical form and `rerouteEdge`

## Description

`RouteCanonicalizer`: polyline → `From` + `Draw` in canonical form (csd-syntax 4.7: tiny jogs, zero segments, minimum stub, tail, automatic route, grid). `rerouteEdge` writes `From`, `Draw` and `To` (D-40), or removes `Draw` when the route is fully automatic.

## Acceptance criteria

- [ ] Every canonical-form rule of csd-syntax 4.7 has a test.
- [ ] Rerouting an edge and re-rendering gives a route whose written part equals the drawn polyline (within the jog threshold).

## Notes

## Result
