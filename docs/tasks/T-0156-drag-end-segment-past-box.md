---
id: T-0156
type: task
phase: 21-polish
module: canvas
status: review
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

- [ ] Spec updated (done, decided in night mode) and approved by the user.
- [x] The first and the last segment can be dragged past either edge of their box, horizontal and vertical; one new segment joins them to the box.
- [x] What is shown while dragging matches the line after the drop.
- [x] Within the box side, dragging works as before.
- [ ] One undo step; canvas and engine tests (done); checked by the user in both editors.

## Notes

Decided on 2026-12-22 (night mode); for the user's check in T-0158:

- **D-219:** the line attaches at the **middle** of the side it was dragged past, also when other lines end there. The end can be dragged along the side afterwards.
- **D-220:** the new segment is at least its arrow head plus 10 units long. Closer to the box than that, the dragged segment goes to that distance or back to the edge, whichever is nearer. A line of one segment does this at each box it is dragged past.
- **D-221:** a dragged segment moves **as a whole, from corner to corner**. Before, a line with a point on its straight part (where a `Draw` path ends) split there, and only one half moved. This also changes how such middle segments are dragged.
- **D-222:** the ends of a line from a box to itself stay on their sides, as before: past the box, such a loop could fold onto itself.

The engine needed no change: `RerouteEditTests` checks that these lines come back exactly as drawn. A larger minimum stub in the settings than the canvas uses can still make the first segment longer after the drop, as for other drags.
