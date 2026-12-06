---
id: T-0023
type: task
phase: 04-module-diagram
module: Diagram
status: done
priority: high
depends-on: [T-0022]
---

# T-0023: Anchors and orthogonal edge routing

## Description

`IEdgeRouter` with `GridRouter`, rewritten from spike T-0003 (branch `spike/T-0003-orthogonal-router`): `From` / `To` anchors (4.6), `Draw` path expansion (4.7) with `routed` and `route`, orthogonal visibility grid + A* (bend penalty, multi-source/target anchor choice, hierarchy side preference, windowed grid), anchor spreading, plus an occupancy penalty for segments used by earlier edges. CSD0100 (`Draw` without `From`).

## Acceptance criteria

- [x] Every row of the 4.7 path table gives the written route; `points[routed - 1]` is the end of the path.
- [x] Automatic parts never cross a box (property test over random layouts) and end exactly on the box border.
- [x] Fixed anchors are kept; free anchors are spread.
- [x] Same input → same output (determinism test).
- [x] AbstractFactory: no edge through a box; total bends within 30 % of the hand-drawn SVG (spike metric).

## Notes

Decision D-34. CSD0100 already came with T-0020. AbstractFactory: 23 bends (reference 18, limit 23), no edge through a box. Known limits: one W·H·4 search array set per search (fine below ~150 boxes); a `Draw` ending inside its own source box makes the automatic part cross that box.

## Result

`IEdgeRouter`, `GridRouter` in `Diagram.Internal`; tests in `RoutingTests.cs`.
