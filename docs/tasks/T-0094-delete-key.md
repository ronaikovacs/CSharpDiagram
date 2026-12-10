---
id: T-0094
type: task
phase: 13-adding-types
module: canvas
status: todo
priority: high
depends-on: [T-0091]
---

# T-0094: Canvas: Delete key on the selection, *Delete Type* and *Remove Base Type* entries

## Description

Delete/Backspace sends one batch for all deletable selected items (D-176); new menu entries for boxes and inheritance lines.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [ ] Mixed selections give one batch; items inside a deleted box are skipped; undeletable ones ignored.
- [ ] No edit while typing in a field or while greyed.
- [ ] Unit tests for the batch builder; checked in the dev harness.
