---
id: T-0102
type: task
phase: 14-renaming-and-constructors
module: canvas
status: review
priority: high
depends-on: [T-0098, T-0101]
---

# T-0102: Canvas: Rename… and double-click on the name; Constructor in the member form

## Description

A name popup for `renameType` from the box menu and a double-click on the box name; the member form offers *Constructor*.

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Rename keeps the box selected (through `renamed`); a rejection shows in the popup.
- [x] Constructor in the member form: access and parameters only.
- [x] Tests; checked in the dev harness.

## Notes

- *Rename…* in the box menu and a double-click on the box header (name or stereotype line) open a name popup, the same popup the palette uses for new types (now shared). OK sends `renameType` and waits for the engine; a rejection shows in the popup. The unchanged name just closes it. The selection follows the box through `renamed` (existing code).
- The member form: *Constructor* shows access and parameters; the name is the box's name without type parameters, shown read-only. Editing a constructor offers only *Constructor*; editing another member does not offer it (the engine cannot change that kind).
- Checked in the dev harness: the header double-click sends `renameType`; editing the constructor sends `editMember` with `kind: constructor`, access and parameters.
- Review: two blockers fixed. The type's name comes from the box id, not the header (`+ Order` with type visibility, `Outer.Inner` for nested types). Editing a constructor focuses Access, since the name is read-only (before, focus stayed on the canvas, so Delete removed the constructor); clicks that open a form no longer let the browser move focus back to the canvas (checked in the dev harness). A header double-click with Shift / Ctrl no longer renames. Left as they are: a triple-click closes the popup again (member rows do the same); a rename popup left open while the text changes keeps the old id (the engine rejects an unknown box).
