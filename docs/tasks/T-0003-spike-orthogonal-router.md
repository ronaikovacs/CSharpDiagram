---
id: T-0003
type: spike
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0003: Orthogonal router and auto-layout approach

## Description

Choose the algorithms behind `IEdgeRouter` and `IAutoLayout` (phase 04): automatic completion from the end of a `Draw` path to the `To` anchor, fully automatic routes, anchor choice when `From`/`To` are absent, avoiding boxes. Candidates: orthogonal visibility graph + A* with bend penalty; simple L/Z-shape heuristics; existing .NET libraries (check licences). For auto-layout: grid placement in free space (v1) and a layered layout for *auto-arrange*.

## Acceptance criteria

- [x] Candidates compared on the AbstractFactory example and one larger synthetic diagram (≥ 30 boxes): quality, speed, code size.
- [x] Result section: chosen algorithms, expected complexity, known weaknesses.
- [x] ADR 0009 / phase 04 outline updated if needed (new ADR 0010; phase 04 outline updated).

## Notes

## Result

Done on 2026-12-05. Code on branch `spike/T-0003-orthogonal-router` (`spikes/T-0003`, never merged). `dotnet run -c Release` prints the metrics below and writes SVGs to `out/`.

**Compared on two diagrams:**

- **AbstractFactory:** 12 boxes and 3 notes as obstacles, with box sizes and the `From`/`To`/`Draw` attributes taken from the `.csd`. The routes of the hand-drawn `AbstractFactory.svg` serve as the reference.
- **Synthetic:** 36 boxes on a jittered grid, with hierarchies, associations, dependencies and some fixed anchors and `Draw` paths. Seeded, so the run is deterministic.

### Routers

| AbstractFactory | Length | Bends | Edges through boxes | Crossings | Overlap | Time |
|---|---|---|---|---|---|---|
| Hand-drawn | 3535 | 18 | 0 | 0 | 0 | – |
| Heuristic L/Z | 3850 | 26 | 1 | 0 | 275 | 0.0 ms |
| Grid A* (plain) | 3650 | 20 | 0 | 0 | 400 | 6.7 ms |
| **Grid A*+** (chosen) | 3718 | 23 | 0 | 0 | 24 | 3.9 ms |
| MSAGL rectilinear | 4563 | 27 | 0 | 1 | 655 | 13.9 ms |

| Synthetic, 36 boxes / 45 edges | Length | Bends | Edges through boxes | Crossings | Overlap | Time |
|---|---|---|---|---|---|---|
| Heuristic L/Z | 32958 | 87 | **27** | 129 | 6353 | 0.1 ms |
| Grid A*+ | 33587 | 112 | 0 | 139 | 6708 | 38 ms |
| MSAGL rectilinear | 35606 | 144 | 0 | 89 | 13004 | 194 ms |

Scaling, time per full render (all edges):

| Boxes / edges | 12 / 14 | 36 / 45 | 64 / 85 | 100 / 127 | 150 / 198 |
|---|---|---|---|---|---|
| Grid A*+ | 1.7 ms | 33 ms | 112 ms | 396 ms | 1165 ms |
| MSAGL | 19 ms | 70–130 ms | 376 ms | 1017 ms | 3036 ms |

**Chosen router (`IEdgeRouter`): our own grid A* ("A*+"), about 300 lines.**

- **Grid:** an orthogonal visibility grid. Its lines are the edges of the boxes and notes inflated by the margin (12), the start and goal stub points, and the middle of every gap between them, so routes run in the middle of channels.
- **Search:** A* over (grid node, direction), with cost = length + bend penalty (30). U-turns are not allowed, and arriving against the needed direction counts as a bend. The heuristic is the Manhattan distance to the nearest goal.
- **Missing `From`/`To`:** all four side midpoints are start or goal candidates in **one** search (multi-source, multi-target). That search is also how the anchor is chosen.
- **Hierarchy edges** (generalization, realization) prefer leaving the derived type from its top and entering the base from its bottom, with a penalty of 5 bends otherwise. This is UML tree style, and several derived types share the middle of the base's bottom side. Without the preference, MacFactory entered IGuiFactory from the right.
- **`Draw`:** the explicit path is expanded first (csd-syntax 4.7). The search starts at its end, in its last direction, and completes the route to the `To` anchor or the router's choice. If the end of the path lies inside a box, that box is not an obstacle for this edge.
- **Anchor spreading** is a second pass. Other edges that meet the same side of a box with router-chosen anchors are spread along it at (k+1)/(n+1), ordered by where their other end is, and routed again. This reduced overlap on AbstractFactory from 400 to 24.
- **Window:** each edge's grid covers only the obstacles within 200 units of the bounding box of its ends. If there is no path, the full grid is used. The resulting routes are identical, and it runs 2–6× faster.
- **Grid construction:** sweeps per row and column. Search arrays are reused with generation stamps.
- **Result:** no edge ever passes through a box, and the output is deterministic (ties are broken by insertion order).

**Expected complexity:** per edge, O(V log V) with V = O(k²) grid nodes, where k is the number of obstacles in the window. In practice, a diagram of 30–40 boxes renders in about 40 ms, and 100 boxes in about 0.4 s.

**Known weaknesses (to tune in phase 04):**

- **Crossings are not minimized.** Edges are routed one after another, with no crossing or overlap cost between them. MSAGL has fewer crossings on the dense synthetic diagram (89 vs 139). Fix: a penalty for grid segments already used by earlier edges.
- **No nudging of parallel segments.** On dense diagrams, different edges share channel middles: overlap of 6708 on the synthetic diagram. Fix: a nudging pass that separates parallel segments in the same channel, or the occupancy penalty above.
- **Route order affects the result.** The router runs in file order, which is deterministic but arbitrary.
- **Large diagrams are slow:** 150 boxes take 1.2 s. Possible fixes: a sparse visibility graph, or caching edge routes when only one box moved.

**Not chosen:**

- **Heuristic L/Z shapes:** ignore obstacles. 27 of 45 edges ran through boxes.
- **MSAGL `RectilinearEdgeRouter`:**
  - Its routes are longer and have more bends, and its overlap is worse here (its nudging did not separate edges that converge on box centres).
  - It is 3–6× slower.
  - Its y axis points up.
  - A `Draw` path's end needs a free floating port.
  - It would be a 1.6 MB dependency for a core feature we want to tune.

### Auto-layout (36 boxes, positions discarded, then routed with A*+)

| Layout | Layout time | Area | Base above derived | Length | Bends | Crossings | Overlap |
|---|---|---|---|---|---|---|---|
| Grid placement | 1 ms | 0.96 Mpx² | 15/16 (by chance) | 21949 | 157 | 113 | 7022 |
| Own layered (Sugiyama-lite, about 90 lines) | 21 ms | 1.74 Mpx² | 16/16 | 16781 | 127 | 58 | 3072 |
| MSAGL Sugiyama | 109 ms | 2.31 Mpx² | 16/16 | 16388 | 84 | **33** | 806 |

- **v1 placement of boxes without `Position`** (app-decisions: Auto-layout): a simple **grid** in the free area below the placed boxes. It is trivial and fast, so we write our own.
- **Auto-arrange (layered):** MSAGL's Sugiyama layout is clearly better: fewer crossings and bends, and connected components are packed separately. Our own layered layout works but needs more work (proper x-coordinate assignment, component packing, crossing reduction) to match it.
  - **MSAGL facts:** NuGet `AutomaticGraphLayout` 1.1.12 targets `netstandard2.0` and has no dependencies; the DLL is 1.6 MB. The last package is from July 2021. The source repository (microsoft/automatic-graph-layout) is MIT-licensed, but the nuspec carries no licence metadata, so check the repository before adopting it.
  - **Decision (user, 2026-12-05):** auto-arrange uses MSAGL's Sugiyama layout behind an `IAutoLayout` adapter ([ADR 0010](../adr/0010-msagl-for-auto-arrange.md)). The licence was checked in the source repository: MIT.

### Phase 04 consequences

- `IEdgeRouter` gets one implementation, `GridAStarRouter`, in `Diagram.Internal`.
- Router settings are internal constants for now: margin, bend penalty, hierarchy side penalty, window.
- `IAutoLayout` gets `GridPlacement` for v1. Auto-arrange uses the MSAGL adapter (ADR 0010).
- No change to the contract or the syntax.
