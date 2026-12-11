---
id: T-0097
type: task
phase: 13-adding-types
module: canvas
status: review
priority: high
depends-on: [T-0095]
---

# T-0097: Canvas: palette with labelled buttons and + Other

## Description

The user's check (2026-12-11): eight icon-only buttons are unclear and too many. Buttons with visible text, *+ Class*, *+ Interface*, *+ Enum* and *+ Other*, which lists the remaining kinds; the name popup asks only the name (D-182; *+ Other* added at the user's request after the first version).

See [phase 13](../plan/13-adding-types.md) and [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Four buttons with visible text; *+ Other* lists the five other kinds; placing mode and cancel as before.
- [x] Default names `Class1`, `Interface1`, `Enum1`.
- [x] Plan updated (D-182; the contract and app-decisions do not name the buttons); tests; checked in the dev harness.

## Notes

- `PALETTE` has three kinds and `OTHER_KINDS` five; buttons show `+ Class`, `+ Interface`, `+ Enum`, `+ Other`. *+ Other* opens a list (arrow keys, Escape); a second click closes it or ends placing mode for a kind picked from it, and it shows as pressed while such a kind is being placed. Default names drop the spaces (`AbstractClass1`).
- The contract and app-decisions don't mention the palette's buttons, so only the phase docs changed.
- Dev harness: *+ Other* → *Record Struct* → click → Enter sent `{"kind":"addType","shape":"recordStruct","name":"RecordStruct1",…}`; a second click on *+ Other* closes its list; *+ Interface*, click, Enter sent `{"kind":"addType","shape":"interface","name":"Interface1",…}`.
