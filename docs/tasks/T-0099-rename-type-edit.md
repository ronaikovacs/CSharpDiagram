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
- `renamed`: ids before that are gone afterwards and exist afterwards with the old name replaced by the new one as a whole word (types, members, edges, notes, hidden elements).
- Golden case `renameType` (IButton → IControl). Comments and `Note` texts are left as written.
