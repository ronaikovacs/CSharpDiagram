---
id: T-0094
type: task
phase: 13-adding-types
module: canvas
status: review
priority: high
depends-on: [T-0091]
---

# T-0094: Canvas: Delete key on the selection, *Delete Type* and *Remove Base Type* entries

## Description

Delete/Backspace sends one batch for all deletable selected items (D-176); new menu entries for boxes and inheritance lines.

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [x] Mixed selections give one batch; items inside a deleted box are skipped; undeletable ones ignored.
- [x] No edit while typing in a field or while greyed.
- [x] Unit tests for the batch builder; checked in the dev harness.

## Notes

- `deletion.ts` `deletionFor` builds the edit: notes (last index first, since note ids are indices), members (lines and member edges with a spec, once each), base edges, then types. Items of a deleted box (members, notes, nested boxes by id prefix, its base edges and those pointing at it) are skipped.
- The key handler sends it on Delete/Backspace unless typing in a field or greyed, as before.
- *Delete Type* is last in the box menu; *Remove Base Type* closes the generalization/realization menu.
- Dev harness: two boxes selected and Delete sent one `batch` of two `deleteType`; the box menu shows *Delete Type*.
- Review: no blockers; added tests for notes of a deleted member, notes of several owners and a member of a nested box; *Delete Type* in the menu acts on the clicked box only, like every menu entry.
