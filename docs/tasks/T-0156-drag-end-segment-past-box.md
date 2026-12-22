---
id: T-0156
type: task
phase: 21-polish
module: canvas
status: todo
priority: high
depends-on: []
---

# T-0156: Drag an end segment past its box

## Description

Requested by the user on 2026-12-22. Today the first or last segment of a line can be dragged sideways only as far as the box side it is attached to (`moveSegment` in `packages/canvas/src/routeEditing.ts` clamps it). It should go further: past the edge of the box, a new segment is added between the box and the dragged one.

```
before              dragged below the box

┌─────┐             ┌─────┐
│  A  │──────►      │  A  │
└─────┘             └──┬──┘
                       └────────►
```

The line then leaves the box at the side it was dragged past (here the bottom), at right angles to the dragged segment. The same holds for the end at the target box, where the new segment carries the arrow head, and for a line of a single segment.

To settle in the spec first ([app-decisions.md](../app-decisions.md), *Route editing*):

- where on the new side the line attaches, clear of the corners;
- how far past the box the segment must be, since the first segment has a minimum length (10 units by default); below that it should stay at the side;
- dragging back over the box within the same drag removes the new segment again;
- a line of one segment dragged past both of its boxes;
- the other line ends on the new side.

The engine should need no change: `rerouteEdge` already takes `From`, `To` and `Draw` from the drawn points. To be checked first.

## Acceptance criteria

- [ ] Spec updated and approved by the user.
- [ ] The first and the last segment can be dragged past either edge of their box, horizontal and vertical; one new segment joins them to the box.
- [ ] What is shown while dragging matches the line after the drop.
- [ ] Within the box side, dragging works as before.
- [ ] One undo step; canvas and engine tests; checked by the user in both editors.
