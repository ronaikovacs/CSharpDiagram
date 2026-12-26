---
id: T-0168
type: task
phase: 23-qualifier-room-and-wiki
module: diagram
status: review
priority: high
depends-on: [T-0167]
---

# T-0168: Boxes grow to fit their qualifiers

## Description

Several qualified associations from one small box were drawn with overlapping qualifier boxes (found in T-0166). The box grows until they fit.

## Acceptance criteria

- [x] Qualifiers of one box do not overlap and stay on its side, for free, written and mixed line ends, also next to other lines and a template box.
- [x] A box with a `Size` grows too; the file does not change.
- [x] A box whose qualifiers fit is drawn as before.

## Notes

- The engine routes, checks each side with qualifiers (`SideFit`), makes the box longer or wider if needed, and routes again. The lines at such a box then keep the sides it was sized for; without that, growing and routing could alternate.
- Ends written close together with `From` would need a huge box. Up to twice the room of all ends the box grows until they fit; beyond that it gets the room of all ends, so that they can be moved apart (D-237).
- Lines of a type to itself share one default start; with qualifiers they are spread as well (found in the review).
- Moving a line at such a box writes its end, which can change which sides the free lines take, as it does without qualifiers. The box then follows.
- Not covered: qualifiers of two different boxes that face each other in a narrow gap, and labels at the target end when many lines reach a small box. The second also happens with plain associations.
