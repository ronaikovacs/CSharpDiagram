# Phase 16 — Auto-arrange and pulling in types

> Code: `Csd.Core.Contracts`, `Csd.Core.Diagram`, `Csd.Core.Editing`, `Csd.Core.Conversion`, `packages/canvas`, `packages/vscode` (small) · Status: **planned** (2026-12-12), tasks are created when the phase starts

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

## Exit criteria

- Every *Scope* row works from the diagram in VS Code, with undo, checked by the user; release 0.5.0 with their go-ahead.
