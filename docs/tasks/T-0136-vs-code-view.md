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

D-209: a classifier for `.csd` (keywords, strings, comments, attributes, numbers) and an `csd` content type. Engine diagnostics go to the Error List; a double-click goes to the line.

## Acceptance criteria

- [ ] The code view is coloured in light and dark.
- [ ] Problems appear in the Error List while typing (after the render debounce) and disappear when fixed.
