---
id: T-0071
type: task
phase: 11-diagram-authoring
module: canvas
status: todo
priority: high
depends-on: [T-0069]
---

# T-0071: Canvas: Diagram Settings popup

## Description

Background menu → *Diagram Settings…* opens a popup: title, member style (UML / C#), dependency-source checkboxes, include and exclude patterns (one per line, with a hint that they take effect on the next *Update from Code*), and a note when type-level dependency attributes exist. OK sends the changed settings as one `batch`.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] Popup shows the current settings from the model; Cancel and Escape send nothing.
- [ ] Only changed settings are sent, as one undo step.
- [ ] Tests in commands / canvas; checked in the dev harness and by the user.
