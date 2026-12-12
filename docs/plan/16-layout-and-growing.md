# Phase 16 — Auto-arrange and pulling in types

> Code: `Csd.Core.Contracts`, `Csd.Core.Diagram`, `Csd.Core.Editing`, `Csd.Core.Conversion`, `packages/canvas`, `packages/vscode` (small) · Status: **in progress** (started 2026-12-13, night mode)

## Goal

Big diagrams become usable without hand layout, and a diagram can grow from what it already references. Both are engine features with a thin host part, so Visual Studio reuses them.

## Entry criteria

- Phase 15 signed off.

## Scope

| # | Item | Source |
|---|---|---|
| 1 | **Auto-arrange**: one command lays out every box in layers (base types above derived types) and writes `Position` for all of them, in one undo step. From the background menu and the Command Palette. | app-decisions *Auto-layout*, [ADR 0010](../adr/0010-msagl-for-auto-arrange.md) (MSAGL Sugiyama) |
| 2 | **Arrange selection**: the same for the selected boxes only, around where they are. | new, needs the selection of T-0107 |
| 3 | **Pull in a type**: a type that is only named (a member's type, a base type) can be added as a box from the code: menu entry on the member or on the type name, the host finds the declaration in the workspace's `.cs` files. | csd-syntax 5.1 ("a later version … pull in") |

## Outline

- Contract (additive): an `arrange` canvas edit (all or a set of boxes); a `pullIn` request that names a type, answered like *Add to Diagram*.
- Diagram: MSAGL layered layout (a new package, ADR 0010) behind an internal interface next to `IAutoLayout`; routes of moved boxes are reset to automatic.
- Host: finding a type's declaration uses the same file search as *Add to Diagram*; with several matches, a quick pick.

## Contract (detailed 2026-12-13)

- `arrange { boxes?: string[] }` (canvas edit, Editing): all visible boxes when `boxes` is absent.
- `Box.references?: string[]` (model): simple names of the types the box names (base list, member and parameter types) that are not drawn; absent when none.
- Canvas → host `pullIn { box: string }`; the host answers with `csd/addTypes`, whose `ConvertParams` gets `types?: string[]` (simple or full names; only those types are added).
- Public in `Csd.Core.Diagram`: `Arrangement.Layered(model, boxes)` → new top-left corner per box. MSAGL stays in `Diagram.Internal` (ADR 0010).

## Tasks

| Task | What | Depends on |
|---|---|---|
| [T-0110](../tasks/T-0110-arrange-engine.md) | Engine: `arrange` edit with MSAGL | — |
| [T-0111](../tasks/T-0111-arrange-ui.md) | Canvas and host: *Arrange All*, *Arrange Selection* | T-0110 |
| [T-0112](../tasks/T-0112-pull-in-type.md) | Pull in a referenced type | — |
| [T-0113](../tasks/T-0113-phase-16-end-to-end.md) | Check in VS Code, release 0.5.0 (user) | all |

## Decisions

| # | Decision | Module |
|---|---|---|
| D-193 | Arrange resets `Draw`, `From` and `To` of the lines touching arranged boxes (old routes and fixed sides rarely fit the new layout); the router draws them fresh. Night decision. | Editing |
| D-194 | An arranged selection keeps the top-left corner of its bounds; boxes outside it don't move, even if they overlap afterwards. Night decision. | Diagram |
| D-195 | *Pull in* works per box: the engine lists the box's referenced types, the host shows the ones it finds in the workspace in a quick pick (instead of one menu entry per name on the canvas, which would list `List`, `Guid` …). Night decision. | Contracts, host |

## Exit criteria

- Every *Scope* row works from the diagram in VS Code, with undo, checked by the user; release 0.5.0 with their go-ahead.
