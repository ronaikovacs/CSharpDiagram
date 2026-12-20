---
id: T-0136
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0134]
---

# T-0136: Code view colouring and Error List

## Description

C# colouring for the code view. How is parked (P-1 in the night report of 2026-12-20): the TextMate grammar did not colour our buffer in T-0129; the user decides between more TextMate work and a classifier of our own (which would amend ADR 0008). Engine diagnostics go to the Error List; a double-click goes to the line.

## Acceptance criteria

- [ ] The code view is coloured in light and dark.
- [ ] Problems appear in the Error List while typing (after the render debounce) and disappear when fixed.
