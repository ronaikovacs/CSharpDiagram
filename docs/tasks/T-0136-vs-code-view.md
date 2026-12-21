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

C# colouring for the code view with a classifier of our own (P-1, decided 2026-12-21; ADR 0008 amendment): keywords, strings, comments, numbers, attributes, in Visual Studio's colours. Engine diagnostics go to the Error List; a double-click goes to the line.

## Acceptance criteria

- [ ] Problems double-click to their line.
- [ ] The code view is coloured in light and dark; the classifier has unit tests.
- [ ] Problems appear in the Error List while typing (after the render debounce) and disappear when fixed.
