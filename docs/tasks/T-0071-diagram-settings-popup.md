---
id: T-0071
type: task
phase: 11-diagram-authoring
module: canvas
status: review
priority: high
depends-on: [T-0069]
---

# T-0071: Canvas: Diagram Settings popup

## Description

Background menu → *Diagram Settings…* opens a popup: title, member style (UML / C#), dependency-source checkboxes, include and exclude patterns (one per line, with a hint that they take effect on the next *Update from Code*), and a note when type-level dependency attributes exist. OK sends the changed settings as one `batch`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] Popup shows the current settings from the model; Cancel and Escape send nothing.
- [x] Only changed settings are sent, as one undo step.
- [x] Tests in commands / canvas; checked in the dev harness. By the user: in T-0080.

## Notes

- Logic in `settingsForm.ts` (pure, tested); the DOM popup is `showSettings` in `canvas.ts`, styled with VS Code input colours.
- *Diagram Settings…* sits in the background menu before *Open as Code* (D-119).
- Title and patterns are trimmed, blank lines dropped; a reordered dependency set is no change (D-120).
- Enter in a one-line field means OK, Ctrl+Enter in the pattern boxes; Escape cancels (D-121).
- Checked in the dev harness: the popup shows the fixture's settings; ticking one source sends one `batch` with only `setDependencies`.
