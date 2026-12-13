---
id: T-0112
type: task
phase: 16-layout-and-growing
module: vscode
status: review
priority: medium
depends-on: []
---

# T-0112: Pull in a type the diagram only names

## Description

A box's menu gets *Add Referenced Type…*. The engine lists, per box, the types it names (base types, member types, parameter types) that are not boxes in the diagram (`Box.references`). The canvas asks the host (`pullIn { box }`); the host finds their declarations in the workspace's `.cs` files (same search as *Add to Diagram*), shows a multi-select quick pick (type and file), and calls `csd/addTypes` with the chosen files and `types` (only those types are added).

## Acceptance criteria

- [x] Contract (additive): `Box.references`, canvas message `pullIn`, `ConvertParams.types`; diagram-contract updated, TypeScript generated.
- [x] Engine: `references` holds simple names, without C# keywords and without types already drawn; `csd/addTypes` with `types` adds only the named types.
- [x] Host: quick pick of the found declarations; nothing found gives an information message; one undo step.
- [x] Tests on engine, canvas and host; wiki updated.

## Notes

- `Box.references` is computed in the Diagram module from the model's `TypeRef`s (no Roslyn there): base types, member types and parameter types with their type arguments, last name segment only; C# keyword types, the type's and method's type parameters and every type the file declares (drawn or not) are left out.
- The host searches the `.csd`'s workspace folder (as *Update from Code*, D-70) with a text pattern (`class|interface|struct|record|enum Name`, `delegate … Name(`); a name declared in exactly one file is pre-selected. All sources go to the engine (partial parts and usings live in other files); it adds only real declarations whose simple name or id is in `types`.
- `csd.pullIn` is not in the Command Palette (it needs a box).
- One undo step: the conversion result is applied as one workspace edit, as for *Add to Diagram*.
- Review: no blockers. Fixed: all sources are sent (partial types split over files kept whole); nested types see their outer type parameters; the delegate pattern no longer crosses braces or lines. Left: library names (`List`, `Guid`) are listed and found nowhere; a simple name adds every type of that name in the workspace (e.g. two nested `State`s).
