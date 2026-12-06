---
id: T-0028
type: task
phase: 05-module-editing
module: editing
status: review
priority: high
depends-on: [T-0027]
---

# T-0028: Route canonical form and `rerouteEdge`

## Description

`RouteCanonicalizer`: polyline → `From` + `Draw` in canonical form (csd-syntax 4.7: tiny jogs, zero segments, minimum stub, tail, automatic route, grid). `rerouteEdge` writes `From`, `Draw` and `To` (D-40), or removes `Draw` when the route is fully automatic.

## Acceptance criteria

- [x] Every canonical-form rule of csd-syntax 4.7 has a test.
- [x] Rerouting an edge and re-rendering gives a route whose written part equals the drawn polyline (within the jog threshold).

## Notes

## Result
`RouteCanonicalizer` (anchor side, path numbers, canonical rules) and `RerouteHandler`. Tail rule: shortest prefix (0..n) whose re-rendered route matches the drawn line within max(jog threshold, grid/2, 1); `To` is added (D-40) only if no prefix fits and the router's end differs from the drawn end. Tests: `RerouteEditTests`.

Review fixes: candidates are compared with the canonical polyline (jogs merged, stub and grid applied; a tiny end jog dropped), not the raw drawn points; `From` takes the side the first segment leaves (corner starts); the D-40 check uses half the jog threshold.
Follow-up (non-blocking): each reroute renders the diagram up to n+2 times; fine for typical diagrams, revisit if it shows in profiles.
