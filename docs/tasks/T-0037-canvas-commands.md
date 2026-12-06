---
id: T-0037
type: task
phase: 07-module-canvas
module: canvas
status: review
priority: high
depends-on: [T-0034]
---

# T-0037: Context menus and commands

## Description

`commands.ts` and the HTML menu (D-49): per-target entries → edits or host messages (`openAsCode`, `export`).

## Acceptance criteria

- [ ] Every non-gesture edit kind of 5.1 is reachable from a menu (collapse, colour, reset size, edge kind, reset route / anchor, add / edit / delete note, hide / show).
- [ ] `openAsCode` carries the element range; `export` sends `{ format: "svg" }`.

## Notes

## Result
