---
id: T-0003
type: spike
phase: 01-planning
module: none
status: doing
priority: high
depends-on: []
---

# T-0003: Orthogonal router and auto-layout approach

## Description

Choose the algorithms behind `IEdgeRouter` and `IAutoLayout` (phase 04): automatic completion from the end of a `Draw` path to the `To` anchor, fully automatic routes, anchor choice when `From`/`To` are absent, avoiding boxes. Candidates: orthogonal visibility graph + A* with bend penalty; simple L/Z-shape heuristics; existing .NET libraries (check licences). For auto-layout: grid placement in free space (v1) and a layered layout for *auto-arrange*.

## Acceptance criteria

- [ ] Candidates compared on the AbstractFactory example and one larger synthetic diagram (≥ 30 boxes): quality, speed, code size.
- [ ] Result section: chosen algorithms, expected complexity, known weaknesses.
- [ ] ADR 0009 / phase 04 outline updated if needed.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*
