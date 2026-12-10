# Phase 11 — Editing settings from the diagram

> Code: `Csd.Core.Contracts`, `Csd.Core.Model`, `Csd.Core.Diagram`, `Csd.Core.Editing`, `packages/canvas` · Status: **done**, signed off 2026-12-10

## Goal

Make the remaining everyday `.csd` settings editable from the diagram, so the user does not have to write the source by hand: file settings, dependency sources, member names and multiplicities, visibility, and type kind. Lines that only exist because of their types (nesting, generalization, realization) cannot be hidden on their own.

## Entry criteria

- v0.1.2 released (2026-12-08); maintenance tasks T-0059–T-0068 done.
- The user has approved this plan, and the spec changes in T-0069 before any code is written ("spec first").

## Scope

The user's review on 2026-12-09 of the settings the diagram could not change yet:

| # | Setting | In this phase |
|---|---|---|
| 1 | `Title` | Yes: *Diagram Settings* popup |
| 2 | `Include` / `Exclude` | Yes: *Diagram Settings* popup. They only steer *Update from Code* (csd-syntax 6.1), so the popup says the diagram changes on the next update |
| 3 | `Canvas(width, height)` | No UI. The canvas should feel infinite (T-0079 checks it does) |
| 4 | `MemberStyle` | Yes: *Diagram Settings* popup |
| 5 | `ShowTypeVisibility` | Later |
| 6 | `ShowDependencies` / `HideDependencies` at file level | Yes: the **only** dependency setting the UI offers in this phase |
| 7 | Dependencies on a type, method or parameter; hiding one dependency line | Later. Existing attributes keep working |
| 8–9 | Role name and multiplicity of a member line | Yes: popup on double-clicking the role name or multiplicity. The role name always equals the member name, so editing it **renames the member**; the multiplicity **changes the member's C# type** |
| 10 | `NoEdge` on a nested type | Removed: a shown nested type always has its nesting line |
| 11 | Accessibility (C# access modifiers) of types and members | Yes: *Accessibility* submenu |
| 12 | Type kind stereotypes | Yes: *Kind* submenu (class, abstract class, static class, interface, struct, record, record struct). Custom stereotypes: later |
| 13 | Hiding a generalization or realization | Not possible: hidden only together with a type at either end |
| 14 | Colours outside the palette | Later |

### Later (not in this phase)

- `ShowTypeVisibility` from the UI (5).
- Dependencies on a type, method or parameter, and hiding a single dependency line (7).
- Custom stereotypes (needs a new attribute) and colours outside the palette (12, 14).
- Format 0.2 is scoped to D-108 here; other 0.2 changes are planned separately.
- `static` / `abstract` modifiers of members and the owner-end multiplicity.
- Reattaching a line to another box; adding boxes and lines; the Visual Studio extension (set aside earlier).

## Outline

New canvas edits (diagram-contract 5.1), each one undo step. The engine rewrites only the affected text.

| Edit | Writes |
|---|---|
| `setTitle { title? }` | `[diagram: Title("…")]`; absent removes it |
| `setMemberStyle { style }` | `[diagram: MemberStyle(…)]`; `uml` removes it (the default) |
| `setDependencies { sources[] }` | One file-level `ShowDependencies(…)` with the sources combined with `\|`; empty removes it. A file-level `HideDependencies` is removed |
| `setScope { include[], exclude[] }` | `Include(…)` / `Exclude(…)`; empty lists remove them |
| `renameMember { member, name }` | The member's identifier; the text argument of a `Label` is removed (D-108) |
| `setMultiplicity { member, multiplicity: "1" \| "0..1" \| "*" }` | The member's C# type: `T`, `T?`, or `List<T>` (an existing collection or array is kept for `*`, and its element type is used for `1` / `0..1`). Multiplicity arguments of the kind attribute (e.g. `Composition("1..*")`) are removed; the kind stays (D-108). Not offered for qualified (dictionary) associations |
| `setAccess { element, access }` | The C# access modifiers of a type or member (`public`, `private`, `protected`, `internal`); `protected internal` and `private protected` show as protected and are replaced only when another value is picked |
| `setTypeKind { box, kind }` | The type's keyword and modifiers (`class`, `abstract class`, `static class`, `interface`, `struct`, `record`, `record struct`); members are kept as they are |

The model (built by the Diagram module from the Model module's existing `FileSettings` and access data) gains what the UI needs to show the current state: file settings (title, member style, dependency sources, include and exclude), the access of boxes and member lines (the C# default when no modifier is written), the type kind of a box (with `abstract` / `static`), and for member lines the current multiplicity text and whether it can be changed.

After `renameMember` the member's id and its line's id change, and ids are opaque to the canvas (diagram-contract 3.2). The edit result reports the renamed ids (`renamed: { from, to }[]`), and the canvas moves its selection to them.

The new edit kinds and model fields are additive: the protocol version stays 0.1.

Canvas:

- Background menu → *Diagram Settings…*: a small popup with the title, member style, dependency-source checkboxes, and include / exclude patterns (one per line).
- Box menu: *Kind ▸* (the list above, current one checked) and *Accessibility ▸* (`public`, `private`, `protected`, `internal`; the edit is `setAccess`).
- Member menu and member line menu: *Accessibility ▸*.
- Double-click on a role name or multiplicity text: popup with the member name and a 1 / 0..1 / * choice. Double-click on the line itself keeps straightening it (D-97).

Diagram:

- `NoEdge` on a nested type has no effect any more and gives a warning; the nesting line is shown whenever the nested type is.
- Generalization and realization lines are hidden only when a type at either end is hidden (check that nothing else hides them).

## Decisions

| # | Decision | Module |
|---|---|---|
| D-100 | The popup for a member line opens on double-clicking its role name or multiplicity; double-clicking the line keeps D-97 (the user's choice, 2026-12-09). | Canvas |
| D-101 | The role name is the member name: editing it renames the member. Member names are not referenced elsewhere in a `.csd`. | Editing |
| D-102 | Picking a multiplicity changes the member's C# type, not a kind-attribute argument (the user's choice, 2026-12-09): `1` → `T`, `0..1` → `T?`, `*` → `List<T>` or the existing collection. | Editing |
| D-103 | The *Kind* list offers only kinds that keep the members: class, abstract class, static class, interface, struct, record, record struct (the user's choice, 2026-12-09). Enum and delegate are left out. | Editing |
| D-104 | The only dependency setting in the UI is the file-level one. Dependency attributes on types, methods and parameters are still read, and the settings popup says when they exist. | Canvas, Editing |
| D-105 | `NoEdge` on a nested type is dropped from the format: it is ignored with a warning. Nesting, generalization and realization lines are hidden only with their types. | Diagram |
| D-106 | No UI for `Canvas(width, height)`: the canvas has no edge to scroll against. The attribute is still read. | Canvas |
| D-107 | The access edit is `setAccess` with the menu label *Accessibility* (the user's choice, 2026-12-09), so it is not confused with `Hide` / `Show`, which the format calls visibility (csd-syntax 4.5). Renames report old and new ids in the edit result so the selection follows. Contract changes are additive; protocol 0.1 is kept. | Contracts, Canvas |
| D-108 | The member's name and C# type are the source of its role name and multiplicity (the user's decision, 2026-12-09). The multiplicity arguments of `Association` / `Aggregation` / `Composition` and the text of `Label` are secondary: the UI never writes them, and renaming or changing the multiplicity removes them. Format 0.2 drops them (T-0081): kinds stay as argument-free markers and `Label` keeps only the position. | Model, Editing |
| D-109 | `DiagramModel.settings`, `Box.access`, `MemberLine.access` are required properties (engine, host and canvas ship together); `Box.shape`, `Edge.access` and `Edge.canSetMultiplicity` are optional because they do not apply to every box or edge. | Contracts |
| D-110 | Renames travel to the canvas in a new host message `renamed { ids }` (not `select`), so the canvas only replaces ids it has selected. | Contracts, VS Code, Canvas |
| D-111 | `renameMember` covers fields, properties and events (the members that can be drawn as lines); methods and record primary-constructor parameters are left for later. In format 0.1 a `Label` text is rewritten to the new name (0.1 has no position-only `Label`). | Editing |
| D-112 | `NoEdge` on a nested type gives warning CSD0105 and is ignored. | Diagram |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0069](../tasks/T-0069-authoring-spec-and-contract.md) | Spec and contract for the new edits and model fields | — |
| [T-0070](../tasks/T-0070-file-settings-edits.md) | Engine: file settings edits | T-0069 |
| [T-0071](../tasks/T-0071-diagram-settings-popup.md) | Canvas: *Diagram Settings* popup | T-0069 |
| [T-0072](../tasks/T-0072-set-visibility-edit.md) | Engine: `setAccess` | T-0069 |
| [T-0073](../tasks/T-0073-visibility-menus.md) | Canvas: *Accessibility* submenus | T-0069 |
| [T-0074](../tasks/T-0074-set-type-kind-edit.md) | Engine: `setTypeKind` | T-0069 |
| [T-0075](../tasks/T-0075-kind-menu.md) | Canvas: *Kind* submenu | T-0069 |
| [T-0076](../tasks/T-0076-rename-and-multiplicity-edits.md) | Engine: `renameMember` and `setMultiplicity` | T-0069 |
| [T-0077](../tasks/T-0077-member-line-popup.md) | Canvas: member line popup | T-0069 |
| [T-0078](../tasks/T-0078-structural-lines-follow-types.md) | Diagram: nesting and inheritance lines follow their types | T-0069 |
| [T-0079](../tasks/T-0079-infinite-canvas-check.md) | Canvas: the canvas feels infinite | — |
| [T-0081](../tasks/T-0081-format-0-2-name-and-type.md) | Format 0.2: no multiplicity arguments, no `Label` text | T-0069 |
| [T-0080](../tasks/T-0080-authoring-end-to-end.md) | End-to-end check in VS Code and release | T-0070–T-0079, T-0081 |

Each engine task and its canvas task touch separate files (`src/Csd.Core` vs `packages/canvas`), so they can run in parallel after T-0069. The user tries each feature pair in the test window before it is marked done.

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Architect | This doc, the user's review | T-0069: spec and contract changes, generated TS types; the user approves them |
| 2 | Implementers (engine, canvas; in parallel per feature) | Task file, contract | Code and tests on `feat/T-NNNN-…` branches; status `review` |
| 3 | Reviewer (separate agent) | PR diff, task file, spec | Blockers and nits; fixes applied before merge |
| 4 | User | Rebuilt extension in the test window | Approval per feature; issues found become maintenance tasks |

**Final say:** the user. Stop and ask before format or contract changes beyond T-0069, releases, and anything listed under *Later*.

## Exit criteria

- All tasks done; `dotnet test`, `npm test`, typecheck and CI green.
- csd-syntax, diagram-contract and app-decisions match the code.
- Every setting marked "Yes" in *Scope* can be changed from the diagram in VS Code, checked by the user.
- The user signs off the phase; release (version proposed: 0.2.0) with their go-ahead.
