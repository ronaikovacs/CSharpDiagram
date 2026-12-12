---
id: T-0110
type: task
phase: 16-layout-and-growing
module: diagram
status: todo
priority: high
depends-on: []
---

# T-0110: Engine: layered auto-arrange (`arrange` edit)

## Description

A new canvas edit `arrange { boxes?: string[] }` lays out the given boxes (all visible boxes when absent) in layers with MSAGL's Sugiyama layout (ADR 0010): base types above derived types. It writes `Position` for every arranged box and resets the routes and anchors (`Draw`, `From`, `To`) of the lines with an end on an arranged box, in one text change (one undo step). An arranged selection keeps the top-left corner of its bounds.

## Acceptance criteria

- [ ] `arrange` in Contracts, diagram-contract 5 and the generated TypeScript.
- [ ] `AutomaticGraphLayout` pinned in `Directory.Packages.props`, used only in `Csd.Core.Diagram.Internal`; an architecture test checks it.
- [ ] Base types end above their derived types; boxes don't overlap; positions are whole numbers (and on the grid when the host has one).
- [ ] Tests: all boxes, a selection (keeps its corner, other boxes don't move), routes and anchors reset, deterministic output.
