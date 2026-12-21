---
id: B-0001
type: bug
phase: 99-maintenance
module: diagram
status: done
priority: high
depends-on: []
---

# B-0001: Lines on one path drawn about a pixel apart

## Description

Reported by the user on 2026-12-21 during the Visual Studio check (T-0138), grid 20 at times: two dashed realization lines that share a vertical trunk into one hollow triangle were drawn as two dashed lines about one pixel apart. The geometry is shared, so VS Code had it too.

## Cause

Lines on one path are drawn once only when their coordinates are exactly equal (T-0105, `sharedLines.ts` and `SvgExporter`). Routes were not in whole units:

1. **Fractional anchors.** Box widths come from `charWidth` (for example 6.05), and an anchor point is `box.x + width × position`, so it was fractional. `Draw` numbers are whole lengths from that anchor, so every bend kept the anchor's fraction. Two routes from different boxes onto one trunk therefore landed at, for example, x = 341.05 and x = 341.25.
2. **Lengths rounded from the canvas's start point.** `rerouteEdge` measured the path from the drawn first point (fractional) and rounded each length. With the grid, bends were snapped to grid points and then moved off them again by the anchor's fraction.
3. **Grid snap away from the end.** With a grid, the bend before the end was snapped to a grid line beside the target anchor (340 instead of 342), so one route got a small hook and the other came in straight: two trunks 2 units apart.

## Fix

- Box sizes are rounded up to whole units (`BoxBuilder`), and anchor points are rounded to whole units along the side (`GridRouter.AnchorPoint`, `RouteCanonicalizer.Point`, half away from zero). Borders, anchors and every `Draw` bend are now whole units.
- `RouteCanonicalizer.Path` measures from the engine's whole anchor point, not the drawn first point.
- With a grid, a coordinate that a bend shares with the drawn end keeps the end's line (the end stays on the target in whole units), so lines into one anchor share their last segment.
- The canvas's own anchor preview (`slideOnBox`, `snapOnSide`) uses the same whole-unit point, so the line does not move by half a unit when the model arrives. Snapping to the middle still gives position 0.5.
- Spec: csd-syntax 4.6 (anchor points are whole units), 4.7 grid rule; diagram-contract 8 (box sizes are whole units).

## Acceptance criteria

- [x] Failing-then-passing test: `RerouteEditTests.TwoDrawnRoutesIntoOneArrowheadShareTheirTrunk` (no grid and grid 20). Before the fix: trunks at 341.05 / 341.25; with grid 20, one hook plus one straight trunk.
- [x] Spec updated first (csd-syntax 4.6, 4.7; diagram-contract 8).
- [x] Goldens regenerated (`CSD_UPDATE_GOLDEN=1`): positions and sizes move by less than one unit.
- [x] The user sees one trunk in the VS extension and in VS Code (hands-on). Seen by the user in Visual Studio (2026-12-21); VS Code uses the same canvas and engine code.
