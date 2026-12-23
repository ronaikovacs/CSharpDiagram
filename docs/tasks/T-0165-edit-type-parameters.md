---
id: T-0165
type: task
phase: 22-templates-and-qualifiers
module: contracts, editing, canvas
status: todo
priority: medium
depends-on: [T-0164]
---

# T-0165: Edit type parameters and constraints in the diagram

## Description

Decision Q4, the last building step. A popup on a type lists its type parameters, any number of them; it adds, renames and removes them and changes their constraints, with either drawing.

- Renaming `T` reaches every use of it in the type: members, base list, constraints, nested types and doc comments.
- To settle in the spec first: what happens to references such as `Repository<Order>` when a parameter is added or removed, and that a parameter still in use cannot be removed.
- Type parameters of methods are not part of this phase.
- Spec first: a new canvas edit. The type's id contains the number of parameters, so the result has to list the changed ids.

## Acceptance criteria

- [ ] It works for types with several parameters, and for making a type generic or not generic.
- [ ] Adding, renaming, removing and changing constraints work in both editors, each with one undo step.
- [ ] A rename changes no other symbol of the same name.
- [ ] The selection, routes and notes survive a changed id.
- [ ] Refused changes show the reason in the popup.
