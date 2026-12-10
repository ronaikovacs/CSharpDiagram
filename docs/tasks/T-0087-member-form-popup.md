---
id: T-0087
type: task
phase: 12-adding-members
module: canvas
status: review
priority: high
depends-on: [T-0082]
---

# T-0087: Canvas: member form popup, + buttons, edit and delete entries

## Description

The *Add Member* / *Edit Member* popup (D-145–D-147), the **+** on compartment headers of the selected box, *Edit Member…* and *Delete Member* in the member and member-line menus, and double-click on a member row.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] Form logic in a pure module with unit tests; the DOM checked in the dev harness.
- [x] Defaults: public property `{ get; set; }`; only valid options shown per box kind.
- [x] Type picker: diagram types, primitives, *Other…*; live preview; engine errors shown inline; Enter / Escape.
- [x] New member selected from `EditResult.added`.

## Notes

- `memberSpecForm.ts` (pure): defaults, options per box (`memberKinds`, shape), `specOf`, local checks, preview line, type choices, `addMember` / `editMember`. DOM in `canvas.ts` (`showMemberForm`).
- OK keeps the form open until the engine answers: the next model closes it, `editRejected` shows the message in the form (D-168).
- **+**: on each compartment separator of the selected box (attributes → property, operations → method, literals → literal); at the bottom when the box has no compartment (D-169).
- Type picker: a list (diagram types, primitives) and *Other…* with a text box. Selecting the new member uses the host's `select` with `added` (T-0082).
- Checked in the dev harness: + opens Add Member with the method preset, submit sends `addMember` and shows the harness's rejection inline; double-click on a member opens Edit Member prefilled.
