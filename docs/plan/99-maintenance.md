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
| Releases | When fixes or features are ready | Version bump (SemVer) in `packages/vscode/package.json`, changelog, then push the tag `v<version>`: the *Release* workflow runs CI, builds both extensions, creates a GitHub release with both VSIX files and publishes them (D-83, T-0147; see below) |
| Refactoring | As needed | Behaviour unchanged; architecture tests must pass |
| Docs | With every change | Specs, contract, ADRs, task index |

Later features (Mermaid export, language server, attribute library, Visual Studio extension, skeleton generation, project loading) are planned as new module phases, not as maintenance.

## Release workflow (D-83, T-0057)

`.github/workflows/release.yml`:

- **Tag `v<version>`** (must equal `packages/vscode/package.json`, else the run fails): runs the CI workflow, then builds both extensions, `csd-vscode-<version>.vsix` on Linux and `csd-visualstudio-<version>.vsix` on Windows (T-0147). The Visual Studio VSIX takes its version from the same `package.json` (ADR 0013), and a packaging test checks it. Then it creates one GitHub release with both files and generated notes. A tag with `-` (e.g. `v0.2.0-rc.1`) makes a pre-release.
- **Stable tags** also publish:
  - the VS Code extension to the Marketplace (`vsce --oidc`) and to Open VSX (secret `OVSX_PAT`, skipped without it);
  - the Visual Studio extension to the Marketplace (`.github/scripts/publish-visualstudio.ps1`, with `src/Csd.VisualStudio/Marketplace/publishManifest.json`; it pins a VsixPublisher version that works, T-0149).
  - The Visual Studio upload is refused (VsixPub0029) unless `Publisher` in `source.extension.vsixmanifest` equals the publisher's display name on the Marketplace, now `ronaikovacs`. Change both together.
  - Each is a separate job, so it can be re-run on its own. No token is stored for the Marketplace: its Trusted Publishing policy trusts this workflow file.
- **Manual run** (*Actions → Release → Run workflow*, on any branch or tag) is the dry run: the same builds; both VSIX files are only workflow artifacts. No release, nothing published.
- **Manual run with `publish_visualstudio_tag`** (e.g. `v1.1.0`, on `main`): publishes only that release's Visual Studio VSIX, with the script and listing text of the branch it runs on. For when that upload failed and the workflow itself needed a fix.
- A failed publish job: **Re-run failed jobs** keeps the release. A release that already exists is not replaced, so *Re-run all jobs* needs it deleted first. That would also publish the other extension again; the Marketplace rejects a version it already has.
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
| D-97 | Double-clicking a line (a segment, without dragging) straightens it when its boxes overlap across it: a horizontal line between their facing left / right sides when they overlap vertically by more than 2 × 12 units, else a vertical one between top / bottom; at the start's height (or x), clamped 12 units clear of the corners; sent as `rerouteEdge`. With no such overlap, or with another box in the way, it resets the route and fixed ends (`resetRoute` / `resetAnchor`, one undo step); a line already straight, or automatic with nothing fixed, is left alone. Box moves and end drags do not straighten (first tried, then dropped at the user's request). | Canvas |
| D-98 | Dragged middle segments and corners snap (snap tolerance, D-86) onto the parallel segments of other lines with the same start box or the same end box (start-to-end does not count); a segment of the same line still wins (D-93). | Canvas |
| D-99 | Box colours sit in one *Colour* submenu of the box menu: a 4 × 2 grid of swatches (None, then seven pale colours; Cyan added to fill the grid) with the current one marked; it opens beside the entry on hover or click. Extends D-49. | Canvas |

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Triager | Bug report | `B-NNNN` file: reproduction, module, priority |
| 2 | Fixer | Bug file | Failing test first, then fix; status `review` |
| 3 | Verifier | Fix + bug file | Reproduction re-run, regression tests pass; status `done` |

**Final say:** the user. Stop and ask before releases, publishing, or any change to the file format or contract.

## Exit criteria

None; the phase runs for the lifetime of the product.
