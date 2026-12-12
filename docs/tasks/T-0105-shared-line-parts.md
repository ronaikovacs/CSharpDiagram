---
id: T-0105
type: task
phase: 15-polish-and-speed
module: canvas
status: review
priority: low
depends-on: []
---

# T-0105: Draw the shared part of joined lines only once

## Description

Reported by the user (2026-12-12, minor). When two or more lines run along the same path, for example several realizations into one interface or generalizations sharing a trunk (`examples/UmlDiagrams`), each line is still drawn in full on top of the others. For solid lines this is invisible. For dashed lines (realization, dependency) the dash patterns start at different points, so the overlap looks like an almost continuous line and is no longer clearly dashed.

The common part should be drawn once, so it looks like one line, and each line then continues on its own.

Notes:

- Only lines that look the same can share a part: same stroke (solid or dashed) and colour. A solid and a dashed line on the same path are left as they are.
- Arrow heads and other end markers are not affected: lines that end in the same point still show one marker there.
- Rendering only: the model, the routes and the `.csd` text do not change. The canvas (`render.ts`) and the SVG export (`SvgExporter`) must draw it the same way.
- Selecting, hovering and dragging still work per line: the shared part belongs to every line that uses it.

## Acceptance criteria

- [x] Overlapping collinear segments of lines with the same style are drawn once, with one continuous dash pattern, on the canvas and in the SVG export.
- [x] A line selected or hovered is highlighted along its whole route, the shared part included.
- [x] Tests cover two dashed lines sharing a trunk, partly overlapping segments, and a solid and a dashed line on the same path (not merged); goldens updated.

## Notes

- `visibleParts` (canvas `sharedLines.ts`) and `SharedLines` (export, `Csd.Core.Export.Internal`) do the same: lines in model order; each draws only the stretches of its horizontal and vertical segments that no earlier line of the same style (solid or dashed) on the same line already drew. A line with nothing shared is drawn exactly as before, so diagrams without overlaps don't change.
- A line with shared parts draws its remaining parts as one path without markers; its arrow head or diamond sits on a stroke-less copy of its end segment (`csd-marker-carrier`), so it stays where it was. Lines that end in one point draw identical markers on top of each other.
- A selected line is drawn last and whole, so its highlight covers the shared part (the canvas only has a selected highlight, no hover highlight).
- Golden: the export of AbstractFactory changes for the two realizations into `IGuiFactory` that share their last stretch.
