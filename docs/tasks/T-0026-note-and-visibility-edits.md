---
id: T-0026
type: task
phase: 05-module-editing
module: editing
status: review
priority: high
depends-on: [T-0025]
---

# T-0026: Note edits, hide and show

## Description

Handlers `addNote`, `moveNote`, `setNoteText`, `deleteNote` (file notes absolute, type/member notes relative to the box, csd-syntax 4.1; note ids diagram-contract 3.2; text escaping), `hide`, `show` (D-38).

## Acceptance criteria

- [x] Note edits on file, type and member owners write the right coordinates and text (escapes for quotes, backslashes, line breaks).
- [x] `deleteNote` removes the indexed `Note` only.
- [x] `hide`/`show` follow D-38 for types, nested types and members; `hide` on a member edge's member hides the member.

## Notes

## Result

`Elements`, `NoteHandlers`, `VisibilityHandlers` in `Editing.Internal`; tests in `NoteAndVisibilityEditTests.cs`.

Review fixes: `moveNote` replaces only x and y (text argument kept as written); string literals escape U+0085, U+2028, U+2029.
Follow-ups (non-blocking, not done): positional records (`record T(L L)`) cannot take member attributes yet (csd-syntax 3.5).
