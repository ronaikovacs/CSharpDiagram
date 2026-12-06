---
id: T-0023
type: task
phase: 04-module-diagram
module: Diagram
status: todo
priority: high
depends-on: [T-0022]
---

# T-0023: Anchors and orthogonal edge routing

## Description

`IEdgeRouter` with `GridRouter`, rewritten from spike T-0003 (branch `spike/T-0003-orthogonal-router`): `From` / `To` anchors (4.6), `Draw` path expansion (4.7) with `routed` and `route`, orthogonal visibility grid + A* (bend penalty, multi-source/target anchor choice, hierarchy side preference, windowed grid), anchor spreading, plus an occupancy penalty for segments used by earlier edges. CSD0100 (`Draw` without `From`).

## Acceptance criteria

- [ ] Every row of the 4.7 path table gives the written route; `points[routed - 1]` is the end of the path.
- [ ] Automatic parts never cross a box (property test over random layouts) and end exactly on the box border.
- [ ] Fixed anchors are kept; free anchors are spread.
- [ ] Same input → same output (determinism test).
- [ ] AbstractFactory: no edge through a box; total bends within 30 % of the hand-drawn SVG (spike metric).

## Notes

## Result
