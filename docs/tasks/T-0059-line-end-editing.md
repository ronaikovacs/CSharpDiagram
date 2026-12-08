---
id: T-0059
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: []
---

# T-0059: Line ends: change side, end segments, snapping

## Description

Reported by the user on 2026-12-08 after using v0.1.1:

1. Dragging a line cannot change which side of the box it is attached to.
2. Removing a small segment at the end of a line gives a line as long as the joined lines plus a segment of constant length at the end.
3. Line ends don't snap together.

## Causes and fixes

1. **Handles under the boxes.** The end handles were drawn in the edges layer, below the boxes; a line end lies on a box border, so a press hit the box and moved it. Handles are now in their own top layer (`csd-handles`). The engine side already worked; moving `From` to another side now also removes the `Draw`, which was drawn for the old side (D-85).
2. **Hook at the end.** When the drawn line's last segment was shorter than the router's 12-unit approach stub, no shorter `Draw` reproduced it, so the writer kept the segment into the box; the router then routed to its stub and came back: a hook of constant length. The router now goes straight in when the path ends in front of the anchor and in line with it (D-87); this also removes tiny jogs from rounded `To` positions.
3. **Snapping.** Read as: a dragged end snaps to the side's middle and to the other line ends on that side (D-86), for the end handle and for a first or last segment dragged sideways.

## Acceptance criteria

- [x] An end handle can be grabbed on a box border and dragged to another side (render test: handles in the top layer; checked in the dev harness).
- [x] `setAnchor` to another side drops `Draw`; same side keeps it (EdgeEditTests).
- [x] A short last segment ends straight, without a hook; no tiny jog at a rounded `To` (RerouteEditTests).
- [x] Ends snap to other ends and the middle (gestures tests).

## Notes

- Not checked by hand in VS Code yet (dev harness only, no engine there).
