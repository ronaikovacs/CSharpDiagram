---
id: T-0099
type: task
phase: 14-renaming-and-constructors
module: editing
status: review
priority: high
depends-on: [T-0098]
---

# T-0099: Engine: renameType

## Description

Rename the type, its parts and constructors, and every reference in the file that resolves to it (D-183).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] References renamed by resolution, not by text (a member or type of another namespace with the same name stays).
- [x] `invalidEdit` for bad or clashing names; `renamed` lists all changed ids.
- [x] Unit tests and a golden case.

## Notes

- `TypeRenamer` (Editing.Internal): renames the identifier on every part, the constructors and destructor, and every `SimpleNameSyntax` (crefs in doc comments included) whose name, with the qualifiers written before it, resolves to the type through the Model's `TypeResolver` in the scope where it is written. Outside types (usings, aliases, `using static`) the enclosing namespaces are tried. String forms of `From` / `To` / `Draw` are renamed when their name resolves to the type (plain strings only; verbatim, raw or escaped strings are left).
- In an expression, a parameter, local or member with the same name comes first (scopes inside a member are not told apart).
- Name capture: after the rename the text is parsed again; every renamed reference must resolve to the new id and every other reference spelled like the new name to what it meant before, else `invalidEdit`.
- `renamed` pairs ids by structure: types through the renames in order (nested types move with them), members of each type in file order, edges by kind, ends and member, notes by owner. Batches of renames work.
- Golden case `renameType` (IButton → IControl). Comments and `Note` texts are left as written.
- Review: two blockers fixed (references through a generic outer type, `O<int>.I`; `renamed` in batches and when an id names another symbol with the old name, now paired by structure). Minors fixed: namespace names and plain usings are not type references; a nested type cannot take its container's name; type parameters in scope shadow types (no false capture refusal); capture in string forms is checked; `[Foo]` for `FooAttribute` is renamed; the parameter scan is cached. The edit pipeline's own slowness on big files (quadratic, also before this task) is [T-0104](T-0104-edit-pipeline-performance.md).
