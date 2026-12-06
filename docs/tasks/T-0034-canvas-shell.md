---
id: T-0034
type: task
phase: 07-module-canvas
module: canvas
status: review
priority: high
depends-on: [T-0033]
---

# T-0034: Viewport, selection, metrics, message bridge, `createCanvas`, dev harness

## Description

`viewport.ts`, `selection.ts`, `metrics.ts`, `bridge.ts`, `canvas.ts`; the dev harness loads the AbstractFactory engine model and logs messages.

## Acceptance criteria

- [x] `ready` is sent with measured metrics; `model` draws; a `model` without model greys the last one out (7.1).
- [x] Selection and viewport survive a model update when ids are unchanged.
- [x] The dev harness renders AbstractFactory (compared by eye with `examples/AbstractFactory/AbstractFactory.svg`).

## Notes

## Result
