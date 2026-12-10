# Phase 12 — Adding, editing and deleting members from the diagram

> Code: `Csd.Core.Contracts`, `Csd.Core.Diagram`, `Csd.Core.Editing`, `packages/canvas` · Status: **done**, signed off 2026-12-10

## Goal

Let the user add, change and delete a type's members without writing C#. A form popup covers every member kind. Drawing a line from one box to another adds an association member or a base type in one step.

## Entry criteria

- Phase 11 checked by the user in VS Code (2026-12-10). Its sign-off and the 0.2.0 release can happen before or together with this phase.
- The user has approved this plan, and the spec and contract changes in T-0082 before any code is written ("spec first").

## Scope

The user's request and answers on 2026-12-10:

| # | Feature | In this phase |
|---|---|---|
| 1 | *Add Member…* popup: a form, not a line to type | Yes |
| 2 | Default member: `public` property `{ get; set; }`; field and the other accesses can be picked | Yes |
| 3 | Type: types used on the diagram and common primitives are offered; *Other…* accepts any C# type | Yes |
| 4 | *Edit Member…* (the same popup, filled in) and *Delete Member* | Yes |
| 5 | Draw a line from a box to a box: association kinds add a member, the inheritance entry adds a base type | Yes |
| 6 | The drop menu shows pictures of the line endings, not the kind names | Yes |

### Later (not in this phase)

- Constructors, operators, indexers and nested types in the form.
- Removing a base type by deleting its line.
- Reordering members.
- Editing record primary-constructor parameters.

## Outline

New canvas edits (diagram-contract 5.1). Each is one undo step, and the engine rewrites only the affected text.

| Edit | Writes |
|---|---|
| `addMember { box, member: MemberSpec, edgeKind? }` | A new declaration placed after the last member of the same kind (D-148). With `edgeKind` aggregation or composition, the kind attribute too |
| `editMember { member, spec: MemberSpec }` | Rewrites the declaration from the spec. Attributes, doc comments and layout attributes stay. A rename reports old and new ids (D-110) |
| `deleteMember { member }` | Removes the declaration with its attributes and doc comment. For a field declaring several variables, only that variable |
| `addBaseType { box, base }` | Adds `base` to the type's base list (generalization or realization, decided by the two types) |

`MemberSpec` (contract record):

- `kind`: `field`, `property`, `method`, `event` or `literal`.
- `name`.
- `type`: the C# type as text; for a method, the return type.
- `access`.
- `isStatic`.
- `modifier`: `none`, `abstract`, `virtual` or `override`.
- `isReadonly`: fields only.
- `accessors`: properties only; `get`, `getSet` or `getInit`.
- `parameters`: methods only; a list of `{ name, type }`.

Model additions (built by Diagram from the Model module):

- `MemberLine.spec` and, for member edges, `Edge.spec`: the member's current `MemberSpec`, for *Edit Member*. Absent for members the form cannot edit, such as synthesized members and record parameters.
- `Box.memberKinds`: the member kinds the type allows. An enum allows only `literal`; an interface allows no fields.
- `DiagramModel.typeNames`: the type names written in the file, both declared and used, for the type suggestions.
- `EditResult.added`: the ids of new members and edges, so the canvas can select them.

All changes are additive, so the protocol stays at 0.1. The file format is unchanged (0.2).

Canvas:

- **Opening the popup:**
  - *Add Member…* in the box menu.
  - A **+** on the Attributes and Operations compartment headers of the selected box, with the kind preset.
  - *Edit Member…* and *Delete Member* in the member and member-line menus.
  - Double-clicking a member row opens *Edit Member*.
- **Member form:**
  - Kind.
  - Access, as in the *Accessibility* submenu.
  - static, abstract/virtual/override, readonly, shown only where valid.
  - Name.
  - Type picker: diagram types, then primitives, then *Other…*.
  - Multiplicity 1 / 0..1 / *, which wraps the type as `setMultiplicity` does.
  - Accessors for properties.
  - Return type and parameter rows for methods.
  - A live preview line and engine errors shown inline.
- **Connector handle:**
  - A small handle on the selected or hovered box. Dragging it draws a line, and dropping it on a box (the same box included) opens the drop menu.
  - The drop menu has pictures of the line endings: association (open arrow), aggregation (hollow diamond), composition (filled diamond), and generalization or realization (hollow triangle, solid or dashed line), whichever is valid for the two types.
  - An association kind opens the member-line popup (name and multiplicity) before anything is written. OK sends one `addMember`.

## Decisions

| # | Decision | Module |
|---|---|---|
| D-145 | Members are added through a form popup, never by typing a declaration (the user's choice, 2026-12-10). | Canvas |
| D-146 | A new member defaults to a `public` property `{ get; set; }`. Kind and access can be changed (the user's choice, 2026-12-10). Interfaces have no fields and write no access modifier; enums only add literals; members of a static class are always static. | Canvas, Editing |
| D-147 | The type picker offers the diagram's type names and common primitives. *Other…* accepts any C# type, and the engine checks that it parses (the user's choice, 2026-12-10). | Canvas, Editing |
| D-148 | A new member goes after the last member of the same kind (fields, properties, events, methods), otherwise at the end of the body. Partial types: the first part. | Editing |
| D-149 | *Edit Member* and *Delete Member* are in this phase (the user's choice, 2026-12-10). Neither is offered for synthesized members or record primary-constructor parameters. | Canvas, Editing |
| D-150 | Lines are drawn from a connector handle, so dragging a box still moves it. The drop menu shows line-ending pictures (the user's choice, 2026-12-10) and only the kinds valid for the two types. | Canvas |
| D-151 | An association drawn as a line opens the name and multiplicity popup first, so adding it is one edit and one undo step. The name defaults to the target type's name, made unique. | Canvas |
| D-152 | The inheritance entry adds a base type (`addBaseType`): a class base only if the type has none, never for a struct, enum or static class, and an interface on any type that can implement it (the user's choice, 2026-12-10). | Editing, Canvas |
| D-153 | The contract changes are additive and the protocol stays 0.1. New ids come back in `EditResult.added`, so the canvas can select the new member. | Contracts |

## Tasks

| Id | Title | Depends on |
|---|---|---|
| [T-0082](../tasks/T-0082-member-editing-spec-and-contract.md) | Spec and contract for member edits and model fields | — |
| [T-0083](../tasks/T-0083-member-specs-in-model.md) | Diagram: member specs, member kinds and type names in the model | T-0082 |
| [T-0084](../tasks/T-0084-add-member-edit.md) | Engine: `addMember` | T-0082 |
| [T-0085](../tasks/T-0085-edit-delete-member-edits.md) | Engine: `editMember` and `deleteMember` | T-0082 |
| [T-0086](../tasks/T-0086-add-base-type-edit.md) | Engine: `addBaseType` | T-0082 |
| [T-0087](../tasks/T-0087-member-form-popup.md) | Canvas: member form popup, **+** buttons, edit and delete entries | T-0082 |
| [T-0088](../tasks/T-0088-draw-to-connect.md) | Canvas: connector handle and drop menu with line-ending pictures | T-0082, T-0087 |
| [T-0090](../tasks/T-0090-one-variable-per-field.md) | One variable per field, public interface members (your phase 11 review) | T-0085 |
| [T-0089](../tasks/T-0089-members-end-to-end.md) | End-to-end check in VS Code and release | T-0083–T-0088 |

The engine tasks touch `src/Csd.Core` and the canvas tasks touch `packages/canvas`. They can run in parallel after T-0082.

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Architect | This doc | T-0082: spec and contract changes, generated TS types |
| 2 | Implementers (engine, canvas) | Task file, contract | Code and tests on `feat/T-NNNN-…` branches; status `review` |
| 3 | Reviewer (separate agent) | PR diff, task file, spec | Blockers and nits; fixes applied before merge |
| 4 | User | Rebuilt extension in VS Code | Approval; issues found become maintenance tasks |

**Final say:** the user. Stop and ask before format changes, contract changes beyond T-0082, releases, and anything listed under *Later*.

## Exit criteria

- All tasks done; `dotnet test`, `npm test`, typecheck and CI green.
- csd-syntax, diagram-contract and app-decisions match the code.
- Every *Scope* row works from the diagram in VS Code, with undo, checked by the user.
- The user signs off the phase; release with their go-ahead.
