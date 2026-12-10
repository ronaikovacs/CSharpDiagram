---
id: T-0087
type: task
phase: 12-adding-members
module: canvas
status: todo
priority: high
depends-on: [T-0082]
---

# T-0087: Canvas: member form popup, + buttons, edit and delete entries

## Description

The *Add Member* / *Edit Member* popup (D-145–D-147), the **+** on compartment headers of the selected box, *Edit Member…* and *Delete Member* in the member and member-line menus, and double-click on a member row.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [ ] Form logic in a pure module with unit tests; the DOM checked in the dev harness.
- [ ] Defaults: public property `{ get; set; }`; only valid options shown per box kind.
- [ ] Type picker: diagram types, primitives, *Other…*; live preview; engine errors shown inline; Enter / Escape.
- [ ] New member selected from `EditResult.added`.
