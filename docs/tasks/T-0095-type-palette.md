---
id: T-0095
type: task
phase: 13-adding-types
module: canvas
status: review
priority: high
depends-on: [T-0091, T-0094]
---

# T-0095: Canvas: palette bar, placing mode and name popup

## Description

A palette bar with one button per kind; click a kind, click the canvas, name the type in a popup (D-179).

See [phase 13](../plan/13-adding-types.md).

## Acceptance criteria

- [x] Escape or the active button cancels placing mode; hidden while greyed.
- [x] Default name is the kind's label made unique; OK sends `addType` and selects the new box.
- [x] The popup stays inside the view (as the member form).
- [x] Tests; checked in the dev harness.

## Notes

- `src/palette.ts` (pure): the eight kinds, the default name (`Class1`, …, skipping names of shown and hidden types), the name check before sending (keywords and clashes are left to the engine, whose `invalidEdit` shows in the popup), and the `addType` edit.
- `canvas.ts`: the bar (toolbar with `aria-pressed` buttons), placing mode (`csd-placing`, crosshair), and the name popup, which waits like the member form. A left click in placing mode places the type, also on a box. Escape, the active button, or the diagram going grey ends placing mode.
- Not in the task text: "fit" now keeps 40 px free above the diagram, so the bar does not cover the top-left box (`fit(…, top)`).
- No DOM tests exist for `canvas.ts`; the DOM parts were checked in the dev harness (placing, crosshair, popup default `Enum1`, popup kept inside the view, the edit `{"kind":"addType","shape":"abstractClass","name":"Shape","x":699,"y":416}`, both ways to cancel). Selecting the new box depends on the host's `added` handling, checked in T-0096.
- Review: no blockers. Fixed: right-click on the bar opens no diagram menu; names with Unicode letters are accepted (as C# allows); closing a popup that had focus gives focus back to the canvas (Delete works right after adding); a doubled doc comment on `fit`. Left as is: a popup stays open when the diagram goes grey (as the other popups do); no arrow-key navigation inside the bar.
