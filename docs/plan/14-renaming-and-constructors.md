# Phase 14 — Renaming types, constructors, association arrows

> Code: `Csd.Core.Contracts`, `Csd.Core.Model`, `Csd.Core.Diagram`, `Csd.Core.Editing`, `Csd.Core.Export`, `packages/canvas` · Status: **in progress** (planned and approved 2026-12-11)

## Goal

Close the gaps the user found in the phase 13 check (2026-12-11): a type can't be renamed from the diagram, constructors can't be added or edited, an association doesn't show its direction, and a multiplicity of 1 adds clutter. Phases 13 and 14 ship in one release (the user's choice).

## Entry criteria

- Phase 13 code merged (T-0091 to T-0095, plus the palette fix T-0097).
- The user has approved this plan; spec and contract changes (T-0098) come before any code.

## Scope

The user's feedback and answers on 2026-12-11:

| # | Feature | In this phase |
|---|---|---|
| 1 | Rename a type from the diagram; every reference to it in the file is renamed too, like an IDE rename | Yes |
| 2 | Add and edit constructors from the diagram (access and parameters) | Yes |
| 3 | A plain association shows an open arrow head at the target end; aggregation and composition keep only their diamond | Yes |
| 4 | A multiplicity of `1` is not shown | Yes |

### Later (not in this phase)

- Renaming across other files (a `.csd` file is self-contained).
- Static constructors, primary constructors, destructors.

## Outline

Contract (additive; the protocol stays 0.1, the file format stays 0.2):

| Change | Rule |
|---|---|
| `renameType { box, name }` | Renames the type on every partial part, its constructors, and every reference in the file that resolves to it (base lists, member and parameter types, type arguments, `typeof` / `nameof`, generic diagram attributes such as `From<T>`, and their string forms). Nested types keep their names; their ids change with the container. `invalidEdit`: not a C# identifier, or a name another type with the same arity already has in that namespace or container. `renamed` lists every id that changes (types, members, edges, notes). |
| `MemberSpecKind` gets `"constructor"` | A constructor's spec has access and parameters; its name is the type's name and it has no type. `addMember` / `editMember` accept it. Static constructors and record primary constructors keep no spec. |
| Association arrow head | diagram-contract 4.x markers: open arrow at the target for `association`. The canvas and the SVG export draw it. |
| Multiplicity `1` | The derived target multiplicity `1` is not shown (csd-syntax 5.1); `0..1` and `*` are. An explicit multiplicity override (0.1 files) is shown as written. |

Canvas:

- *Rename…* in the box menu, and a double-click on the box name, open a name popup (as the member popup); OK sends `renameType`, and the box stays selected (via `renamed`).
- The member form offers *Constructor*: no name or type fields, the name shown is the type's.

## Decisions

| # | Decision | Module |
|---|---|---|
| D-182 | The palette bar has buttons with visible text: *+ Class*, *+ Interface*, *+ Enum* and *+ Other*, which lists the other kinds (abstract class, static class, struct, record, record struct); the popup asks only the name (the user's choices, 2026-12-11). Replaces the eight icon buttons of D-179. | Canvas |
| D-183 | Renaming a type renames every reference to it in the file (the user's choice, 2026-12-11). | Editing |
| D-184 | Constructors get a spec and can be added and edited (access, parameters). | Model, Editing, Canvas |
| D-185 | A plain association has an open arrow head at the target; aggregation and composition only a diamond (the user's choice, 2026-12-11). | Diagram, Export, Canvas |
| D-186 | A derived multiplicity of `1` is not shown. | Diagram |
| D-187 | Phases 13 and 14 ship in one release (the user's choice, 2026-12-11); the check of phase 13 (T-0096) is folded into T-0103. | — |
| D-188 | `memberKinds` lists `constructor` after `property` (the compartment order); not for static classes (night decision, T-0100). | Diagram, Canvas |
| D-189 | Target labels of a plain association start past the arrow head (10 along the line) instead of moving further sideways (night decision, T-0101). | Diagram |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0098](../tasks/T-0098-rename-constructors-spec.md) | Spec and contract: `renameType`, constructor specs, association arrow, multiplicity 1 | — |
| [T-0099](../tasks/T-0099-rename-type-edit.md) | Engine: `renameType` | T-0098 |
| [T-0100](../tasks/T-0100-constructor-specs.md) | Engine: constructor specs, `addMember` / `editMember` for constructors | T-0098 |
| [T-0101](../tasks/T-0101-association-arrow-multiplicity.md) | Diagram, export, canvas: association arrow head, multiplicity 1 hidden | T-0098 |
| [T-0102](../tasks/T-0102-rename-and-constructor-ui.md) | Canvas: *Rename…* and double-click on the name; *Constructor* in the member form | T-0098 |
| [T-0103](../tasks/T-0103-phases-13-14-end-to-end.md) | End-to-end check of phases 13 and 14 in VS Code, and release | T-0097, T-0099–T-0102 |

T-0099 and T-0100 both touch `src/Csd.Core/Editing` and run one after the other. T-0101 and T-0102 both touch `packages/canvas` and run one after the other.

## Agents and handoffs

As phase 13: architect (T-0098), implementers on `feat/T-NNNN-…` branches, a separate reviewer agent per task, the user for the check in VS Code.

**Final say:** the user. Stop and ask before format changes, contract changes beyond T-0098, releases, and anything listed under *Later*.

## Exit criteria

- All tasks done; `dotnet test`, `npm test`, typecheck and CI green.
- csd-syntax, diagram-contract and app-decisions match the code.
- Every *Scope* row of phases 13 and 14 works from the diagram in VS Code, with undo, checked by the user.
- The user signs off both phases; release with their go-ahead.
