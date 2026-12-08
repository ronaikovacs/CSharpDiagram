# Phase 99 — Maintenance

## Goal

Keep the released extension healthy: fix bugs, update dependencies, ship releases, refactor and keep the docs current.

## Entry criteria

- Milestone M5 (v1 release candidate) reached.

## Recurring work

| Work | Cadence | Notes |
|---|---|---|
| Bug triage | On new bugs | `B-NNNN` files in [../tasks/](../tasks/README.md), priority and module set |
| Dependency updates | Monthly | NuGet (`Directory.Packages.props`), npm (`package-lock.json`), .NET SDK (`global.json`), VS Code engine version |
| Releases | When fixes or features are ready | Version bump (SemVer) in `packages/vscode/package.json`, changelog, then push the tag `v<version>`: the *Release* workflow runs CI, builds the VSIX and creates a GitHub release with it (D-83). Marketplace publish later (needs a publisher account; user does the publishing) |
| Refactoring | As needed | Behaviour unchanged; architecture tests must pass |
| Docs | With every change | Specs, contract, ADRs, task index |

Later features (Mermaid export, language server, attribute library, Visual Studio extension, skeleton generation, project loading) are planned as new module phases, not as maintenance.

## Release workflow (D-83, T-0057)

`.github/workflows/release.yml`:

- **Tag `v<version>`** (must equal `packages/vscode/package.json`, else the run fails): runs the CI workflow, builds the extension and the engine, packages `csd-vscode-<version>.vsix`, and creates a GitHub release with the VSIX and generated notes. A tag with `-` (e.g. `v0.2.0-rc.1`) makes a pre-release.
- **Manual run** (*Actions → Release → Run workflow* on a branch): the same build; the VSIX is only a workflow artifact, no release.
- A release that already exists is not replaced: delete it (or use a new tag) before re-running.
- The engine is published with English resources only (`SatelliteResourceLanguages=en`); its XML docs are left out of the VSIX.

To release: bump the version, commit, then

```powershell
git tag v0.1.0
git push origin v0.1.0
```

## Decisions

| Id | Decision | Where |
|---|---|---|
| D-83 | Release workflow: see above. | CI |
| D-85 | `setAnchor` that moves `From` to another side also removes the edge's `Draw` (diagram-contract 5.1). | Editing |
| D-86 | A dragged line end (end handle, or a first or last segment dragged sideways) snaps to the side's middle and to the other line ends on that side, within two click tolerances (6 screen pixels). | Canvas |
| D-87 | A `Draw` path that ends in front of the target anchor and in line with it goes straight in when nothing is in the way (csd-syntax 4.7 *End*); before, a short last segment got a hook from the router's 12-unit approach stub, and the writer kept the segment into the box. The end stays on the target side; a fixed `To` is tried first, then free sides by the router's preference, so a tree edge lined up with a side's middle may enter that side. | Diagram |
| D-88 | A dragged line end goes to the side the pointer is furthest beyond when it is outside the box (the nearest side when inside), so moving past a corner switches sides; it stays 12 units (the router's margin) from the corners, or in the middle of a shorter side. An end exactly on a corner made a small hook under the arrow head. | Canvas |
| D-89 | A box's context menu has *Show …* entries for its hidden members, besides the background menu's list of all hidden elements. | Canvas |
| D-90 | A member listed only because of `NoEdge` carries `noEdge` on its `MemberLine`; its context menu offers *Show as Association / Aggregation / Composition*, sent as `setEdgeKind` with the member id (diagram-contract 4.1, 5.1). Before, *No Edge* could only be undone in the text. | Contracts, Diagram, Editing, Canvas |
| D-91 | Both ends of every edge have invisible drag targets above the boxes: a circle of radius 5 units on the end point and, where the end has a marker (arrow head, triangle, diamond, ⊕), a band over the whole marker, 2 units wider on each side. A line end can be dragged without selecting the line first; a click there selects the line. | Canvas |
| D-92 | `rerouteEdge`: a drawn polyline that runs back through its source box starts where it last leaves that box, and one that enters its target box early ends where it first enters it (more than one unit inside counts); `From` / `To` then follow from those points (diagram-contract 5.1). Before, collapsing a loop so the line ran back through its own box kept the old `From` side and the router drew a longer loop. | Editing |
| D-93 | A dragged middle segment snaps onto the line of another parallel segment of the same route within the snap tolerance (D-86), so collapsing two segments is exact. | Canvas |
| D-94 | Moving a box adapts the drawn routes of its lines (app-decisions *Route editing*); the canvas sends `batch [moveBox, rerouteEdge…]` as one undo step and shows the adapted routes while dragging (replaces D-48's simple paths for lines with a drawn route). The step goes 10 units past the end's marker (or 10 units from the box without one). An end segment that would get shorter than that keeps its length and the corner after it moves with the box instead. A line attached to the box at both ends moves with it unchanged. | Canvas |
| D-95 | A drawn route whose last segment ends inside the target box, entering through the side the end is fixed to, is cut back to that side (a rounded `Draw` can end half a unit inside). Before, the router turned back out and in again, drawing a second end. | Diagram |
| D-96 | A drawn route that stops on a fixed `To` side, or nearer to it than the router's stub (12 units), goes straight in where it meets the side, even when that is off the `To` position (a moved box shifts the position). Before, the router turned back to the stub, drawing a second end. Free ends keep the one-unit rule, so `rerouteEdge` still writes `To` only when needed (D-40). The last segment must run into the side, and `to.position` stays the written value, not the drawn end. | Diagram |
| D-97 | Straight lines between overlapping boxes (app-decisions *Route editing*). On a box move, a line with one end on the moved box that would have two corners (a drawn route after D-94, or an automatic line that has two corners now, or is straight and the box moves across it) becomes a straight `rerouteEdge` when its end sides face each other, the boxes overlap across the line by more than 2 × 12 units and no other box is in the way; it stays at the other end's position, clamped 12 units clear of the corners. The straightened line is written as a drawn route, so an automatic line stops being automatic. An end dragged to a point from which a straight line reaches the other end's side, when that side faces it (in the same overlap), sends that straight line as `rerouteEdge` instead of `setAnchor`; the other end moves along its side to line up. The suggested alternative, straightening on double-click, was not taken. | Canvas |
| D-98 | Dragged middle segments and corners snap (snap tolerance, D-86) onto the parallel segments of other lines with the same start box or the same end box (start-to-end does not count); a segment of the same line still wins (D-93). | Canvas |

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Triager | Bug report | `B-NNNN` file: reproduction, module, priority |
| 2 | Fixer | Bug file | Failing test first, then fix; status `review` |
| 3 | Verifier | Fix + bug file | Reproduction re-run, regression tests pass; status `done` |

**Final say:** the user. Stop and ask before releases, publishing, or any change to the file format or contract.

## Exit criteria

None; the phase runs for the lifetime of the product.
