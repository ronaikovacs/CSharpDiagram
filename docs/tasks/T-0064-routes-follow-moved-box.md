---
id: T-0064
type: bug
phase: 99-maintenance
module: canvas
status: review
priority: high
depends-on: [T-0063]
---

# T-0064: Drawn routes follow a moved box

## Description

Reported by the user on 2026-12-08: after moving AppConfig, its line kept the route drawn earlier ("right 140, down"), which now stopped beside the box, so the router hooked into the box's left side.

The user's rule: moving a box parallel to a line's end segment makes that segment shorter or longer. Moving it on the other axis moves the end segment and makes the closest segment parallel to the movement shorter or longer; if the moved segment would cross another box, the end segment gets a step instead, close to the moved box but past the arrow head.

## Acceptance criteria

- [x] Spec: app-decisions *Route editing*, D-94.
- [x] Moving a box sends `batch [moveBox, rerouteEdge…]` for its lines with a drawn route, and shows the adapted routes while dragging.
- [x] Along / across / crossing / straight-line / short end segment cases tested; batch checked through the engine on the example.
