---
id: T-0039
type: bug
phase: 07-module-canvas
module: canvas
status: done
priority: high
depends-on: []
---

# T-0039: High-contrast theme and note-drag connector

## Description

Found by the user in the dev harness (2026-12-07):

1. High-contrast theme: lines vanished (white lines on the light fallback background). The theme now has its own fallbacks (black background, white lines and text); the status box text is dark on its light background in every theme.
2. Dragging a note moved the owner end of its connector instead of the note end. The engine sends the connector owner → note; the contract said "from the note to its owner". The contract wording now matches the engine (first point = owner, last point = note), and the canvas moves the last point.

## Acceptance criteria

- [x] High-contrast theme shows lines, boxes and text in the dev harness.
- [x] While a note is dragged, its connector keeps the owner end and moves the note end (Vitest + harness).
- [x] diagram-contract 4.3, `Note.cs` and the generated TypeScript say owner → note.
