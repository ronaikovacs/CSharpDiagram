---
id: T-0111
type: task
phase: 16-layout-and-growing
module: canvas
status: review
priority: high
depends-on: [T-0110]
---

# T-0111: Canvas and host: *Arrange All* and *Arrange Selection*

## Description

The background menu gets *Arrange All*; with two or more boxes selected, the box menu gets *Arrange Selection*. The Command Palette gets *CSD: Arrange All*. Each sends one `arrange` edit.

## Acceptance criteria

- [x] Menus and command send `arrange` (all, or the selected boxes).
- [x] Undo restores the old layout in one step.
- [x] Wiki (editor, shortcuts) updated; canvas tests cover the menu entries.

## Notes

- Background menu: *Arrange All* after *Fit to Window* (only with two or more boxes). Box menu: *Arrange Selection* at the top when two or more boxes are selected and the right-clicked box is one of them (selected members, lines and notes are ignored).
- *CSD: Arrange All* (`csd.arrangeAll`, palette only in a diagram editor) runs through the first open canvas's session as an `arrange` edit for the current document version; every canvas of the document renders the result.
- Undo is one step because the engine returns one text change (T-0110).
- Review: no blockers. Fixed: the palette command uses the first canvas that is ready and says so when none is. Left: on a greyed diagram the engine refuses the edit (`unreadableText`) and the canvas shows it, as for other edits.
