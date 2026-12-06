---
id: T-0040
type: bug
phase: 07-module-canvas
module: canvas
status: done
priority: high
depends-on: []
---

# T-0040: Note line follows a dragged class

## Description

Found by the user in the dev harness (2026-12-07): dragging a class moved its notes, but each note's line kept its class end where it was. The drag preview now moves the whole line (`Provisional.connectors`), since the class and the note move together.

## Acceptance criteria

- [x] While a class is dragged, the lines of its notes (and of notes on its listed members) move with it, both ends (Vitest + harness).
