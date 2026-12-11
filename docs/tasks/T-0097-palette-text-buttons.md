---
id: T-0097
type: task
phase: 13-adding-types
module: canvas
status: review
priority: high
depends-on: [T-0095]
---

# T-0097: Canvas: palette with three labelled buttons

## Description

The user's check (2026-12-11): eight icon-only buttons are unclear and too many. Three buttons with visible text, *+ Class*, *+ Interface* and *+ Enum*; the name popup asks only the name; other kinds come from the box's *Kind* menu (D-182).

See [phase 13](../plan/13-adding-types.md) and [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Three buttons with visible text; placing mode and cancel as before.
- [x] Default names `Class1`, `Interface1`, `Enum1`.
- [x] Plan updated (D-182; the contract and app-decisions do not name the buttons); tests; checked in the dev harness.

## Notes

- `PALETTE` has three kinds; buttons show `+ Class`, `+ Interface`, `+ Enum` with a tooltip on how to place. The popup asks only the name, as before.
- The contract and app-decisions don't mention the palette's buttons, so only the phase docs changed.
- Dev harness: three buttons; *+ Interface*, click, Enter sent `{"kind":"addType","shape":"interface","name":"Interface1",…}`.
