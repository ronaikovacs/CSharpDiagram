---
id: T-0165
type: task
phase: 22-templates-and-qualifiers
module: contracts, editing, canvas
status: review
priority: medium
depends-on: [T-0164]
---

# T-0165: Edit type parameters and constraints in the diagram

## Description

Decision Q4, the last building step. A popup on a type lists its type parameters, any number of them; it adds, renames and removes them and changes their constraints, with either drawing.

- Renaming `T` reaches every use of it in the type: members, base list, constraints, nested types and doc comments.
- **References in the file** (decided by the user, 2026-12-23): adding a parameter fills in `object`, so `Repository<Order>` becomes `Repository<Order, object>` and its lines stay. Making a type generic does the same (`Repository` → `Repository<object>`). Removing a parameter drops its argument from the references.
- A parameter still used inside the type cannot be removed.
- Type parameters of methods are not part of this phase.
- Spec first: a new canvas edit. The type's id contains the number of parameters, so the result has to list the changed ids.

## Acceptance criteria

- [x] It works for types with several parameters, and for making a type generic or not generic.
- [x] Adding, renaming, removing and changing constraints work in both editors, each with one undo step.
- [x] References follow when a parameter is added or removed, and no line disappears.
- [x] A rename changes no other symbol of the same name.
- [x] The selection, routes and notes survive a changed id.
- [x] Refused changes show the reason in the popup.

## Notes

- D-235: inside the type itself, where it is named with its own type parameters, a new one is passed on instead of `object`: `Node<T> Next` becomes `Node<T, U> Next`, and making `Node` generic gives `Node<T> Next`. Outside the type it is always `object`, as decided. `cref`s get the new name, because C# allows only names there.
- D-236: existing type parameters keep their order and new ones go last; the popup has no way to move them.
- The popup opens from *Type Parameters…* in the box's menu and by a double-click on the dashed box.
- A removed type parameter's `typeparam` doc comment goes with it.
- Tried with the real engine in the browser: rename and add in one step, a refused removal (the message says where it is used), light and dark theme.
