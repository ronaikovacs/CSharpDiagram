# Phase 13 — Adding and deleting types from the diagram

> Code: `Csd.Core.Contracts`, `Csd.Core.Editing`, `packages/canvas` · Status: **signed off** 2026-12-11 (released in v0.3.0)

## Goal

Let the user build a diagram from an empty file without writing C#. A palette bar adds boxes of every type kind. The Delete key removes whatever is selected and can be deleted: notes, members, member lines, types and inheritance lines.

## Entry criteria

- Phase 12 signed off and v0.2.1 released (2026-12-10).
- The user has approved this plan, and the spec and contract changes in T-0091 before any code is written ("spec first").

## Scope

The user's request and answers on 2026-12-10:

| # | Feature | In this phase |
|---|---|---|
| 1 | Delete key removes the selected deletable items | Yes |
| 2 | Deletable: notes, members, member lines (as in their menus today), plus types and generalization/realization lines | Yes |
| 3 | Deleting a type also removes it from other types' base lists; members typed with it keep the name as written | Yes |
| 4 | A palette bar on the canvas adds a box of any kind: click a kind, click the canvas, type the name | Yes |

### Later (not in this phase)

- Renaming a type from the diagram.
- Adding delegates; generic type parameters in the palette.
- Dragging from the palette (click, then click to place, is enough for now).
- A confirmation before deleting (undo restores everything).

## Outline

New canvas edits (diagram-contract 5.1). Each is one undo step.

| Edit | Writes |
|---|---|
| `addType { shape: NewTypeShape, name, x, y }` | `[Position(x, y)]` and an empty `public` declaration of that kind (`public abstract class Name { }`, `public enum Name { }`, …), after the last top-level type, in that type's namespace; with no type, at the end of the file. `EditResult.added` has the new box id |
| `deleteType { box }` | Removes every part of the type in the file with its attributes and doc comment (so also its notes, `Hide`, layout) and nested types; delegates too. Removes the type and its nested types from the base lists of the other types; an emptied base list loses its `:` |
| `removeBaseType { edge }` | Removes the base-list entry a generalization or realization edge is drawn for (on every partial part, with base-constructor arguments) and the `From` / `To` / `Draw` attributes for it; an emptied list loses its `:` |

`NewTypeShape` is `TypeShape` plus `enum`.

All changes are additive, so the protocol stays at 0.1. The file format is unchanged (0.2).

Canvas:

- **Delete key:**
  - It removes every deletable selected item in one batch (one undo step). That covers notes, members with a spec, member lines with a spec, boxes, and generalization/realization lines.
  - Items inside a box that is also being deleted are skipped. Items that can't be deleted (dependency lines, synthesized members) are skipped silently.
  - Backspace does the same, as it already does for notes.
- **Menus:**
  - *Delete Type* in the box menu.
  - *Remove Base Type* in the menu of a generalization or realization line.
- **Palette bar:**
  - A small bar at the top left of the canvas with buttons with visible text: *+ Class*, *+ Interface*, *+ Enum* and *+ Other*, which lists the remaining kinds (D-182, after the user's check on 2026-12-11; first built with eight icon buttons).
  - Clicking a kind enters placing mode: the cursor becomes a crosshair, the next click on the canvas places the box, and Escape or clicking the kind again cancels.
  - The click opens a small name popup at that point. The name defaults to the kind's label made unique (`Class1`, `Interface1`, …). OK sends `addType`, and the new box is selected.
  - The bar is hidden while the diagram is greyed (parse error).

## Decisions

| # | Decision | Module |
|---|---|---|
| D-176 | The Delete key removes all deletable selected items in one batch; items whose box is deleted too are skipped, undeletable ones are ignored (the user's choice, 2026-12-10). | Canvas |
| D-177 | Types and generalization/realization lines are deletable (the user's choice, 2026-12-10). Removing a base by deleting its line replaces the *Later* item of phase 12. | Editing, Canvas |
| D-178 | Deleting a type removes it from other types' base lists; members typed with it, and other text naming it, stay as written (the user's choice, 2026-12-10). | Editing |
| D-179 | New boxes come from a palette bar: click a kind, click the canvas, name it in a popup (the user's choice, 2026-12-10). The declaration is `public`, empty, with `Position` at the click point. | Canvas, Editing |
| D-182 | The palette has labelled buttons: class, interface, enum, and *Other* for the rest; see [phase 14](14-renaming-and-constructors.md). | Canvas |
| D-180 | A new type goes after the last top-level type, in its namespace (file-scoped or block); with none, at the end of the file. `invalidEdit` for a name that is not a C# identifier (keywords, `@`) or that a non-generic type in that namespace already has; a name equal to a diagram attribute's gets `Csd.`-qualified attributes. | Editing |
| D-181 | The contract changes are additive and the protocol stays 0.1. `NewTypeShape` adds `enum` to `TypeShape` without changing `setTypeKind`. | Contracts |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0091](../tasks/T-0091-type-edits-spec-and-contract.md) | Spec and contract for `addType`, `deleteType`, `removeBaseType` | — |
| [T-0092](../tasks/T-0092-add-type-edit.md) | Engine: `addType` | T-0091 |
| [T-0093](../tasks/T-0093-delete-type-edits.md) | Engine: `deleteType` and `removeBaseType` | T-0091 |
| [T-0094](../tasks/T-0094-delete-key.md) | Canvas: Delete key on the selection, *Delete Type* and *Remove Base Type* entries | T-0091 |
| [T-0095](../tasks/T-0095-type-palette.md) | Canvas: palette bar, placing mode and name popup | T-0091, T-0094 |
| [T-0096](../tasks/T-0096-types-end-to-end.md) | End-to-end check in VS Code and release | T-0092–T-0095 |

The engine tasks touch `src/Csd.Core`, and the canvas tasks touch `packages/canvas`. They can run in parallel after T-0091; T-0094 and T-0095 both touch `canvas.ts`, so they run one after the other.

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Architect | This doc | T-0091: spec and contract changes, generated TS types |
| 2 | Implementers (engine, canvas) | Task file, contract | Code and tests on `feat/T-NNNN-…` branches; status `review` |
| 3 | Reviewer (separate agent) | PR diff, task file, spec | Blockers and nits; fixes applied before merge |
| 4 | User | Rebuilt extension in VS Code | Approval; issues found become maintenance tasks |

**Final say:** the user. Stop and ask before format changes, contract changes beyond T-0091, releases, and anything listed under *Later*.

## Exit criteria

- All tasks done; `dotnet test`, `npm test`, typecheck and CI green.
- csd-syntax, diagram-contract and app-decisions match the code.
- Every *Scope* row works from the diagram in VS Code, with undo, checked by the user.
- The user signs off the phase; release with their go-ahead.
