---
id: T-0105
type: task
phase: 15-polish-and-speed
module: canvas
status: todo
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

- [ ] Overlapping collinear segments of lines with the same style are drawn once, with one continuous dash pattern, on the canvas and in the SVG export.
- [ ] A line selected or hovered is highlighted along its whole route, the shared part included.
- [ ] Tests cover two dashed lines sharing a trunk, partly overlapping segments, and a solid and a dashed line on the same path (not merged); goldens updated.
