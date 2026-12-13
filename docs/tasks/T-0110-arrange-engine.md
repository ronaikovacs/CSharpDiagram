---
id: T-0110
type: task
phase: 16-layout-and-growing
module: diagram
status: review
priority: high
depends-on: []
---

# T-0110: Engine: layered auto-arrange (`arrange` edit)

## Description

A new canvas edit `arrange { boxes?: string[] }` lays out the given boxes (all visible boxes when absent) in layers with MSAGL's Sugiyama layout (ADR 0010): base types above derived types. It writes `Position` for every arranged box and resets the routes and anchors (`Draw`, `From`, `To`) of the lines with an end on an arranged box, in one text change (one undo step). An arranged selection keeps the top-left corner of its bounds.

## Acceptance criteria

- [x] `arrange` in Contracts, diagram-contract 5 and the generated TypeScript.
- [x] `AutomaticGraphLayout` pinned in `Directory.Packages.props`, used only in `Csd.Core.Diagram.Internal`; an architecture test checks it.
- [x] Base types end above their derived types; boxes don't overlap; positions are whole numbers (and on the grid when the host has one).
- [x] Tests: all boxes, a selection (keeps its corner, other boxes don't move), routes and anchors reset, deterministic output.

## Notes

- `Arrangement.Layered` (public, `Csd.Core.Diagram`) runs MSAGL's Sugiyama layout (`LayeredLayout`, `Diagram.Internal`) on the chosen boxes: hierarchy edges point from the base type (MSAGL puts sources on top), y flipped, layer gap 60, node gap 40, a box's notes part of its node. Lines are left to the router.
- `ArrangeHandler` writes `Position` per box in id order and removes `Draw`/`From`/`To` only on lines that have any (each write parses again).
- Timing: 200 types (Big200) 5.4 s for the whole edit, including the renders before and after.
- Third-party notice for MSAGL (MIT) is due with the public release (phase 18, licence step).
- Review: no blockers. Fixed: gaps grow by the grid step (snapping could overlap boxes); spec says an empty `boxes` does nothing and a selection may land over other boxes. Left: the edit is not cancellable midway and notes owned by a line keep their place (both minor).
