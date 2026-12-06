---
id: T-0033
type: task
phase: 07-module-canvas
module: canvas
status: review
priority: high
depends-on: []
---

# T-0033: `SvgNode`, renderer, styles

## Description

`svg.ts`, `render.ts`, `styles.ts` per the phase 07 contract (diagram-contract 4).

## Acceptance criteria

- [x] Every element of diagram-contract 4 is drawn: boxes with header / stereotype / compartments / member styles, edges with the markers and dashes of 4.2, labels, qualifiers, notes with connectors.
- [x] Hit targets carry `data-id` / `data-part` (D-47).
- [x] Vitest tests render the AbstractFactory engine model and check counts, markers and positions.

## Notes

## Result
`svg.ts` (virtual tree, `toDom`, `toMarkup`), `render.ts` (boxes, edges, markers, labels, qualifiers, notes, handles, provisional geometry), `styles.ts` (theme variables with fallbacks). Tests: `test/render.test.ts` on the AbstractFactory engine model.
