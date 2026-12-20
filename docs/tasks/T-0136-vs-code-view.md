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

**The colouring part waits for the user's decision P-1 (docs/reports/2026-12-20-night.md); do the Error List first.** C# colouring for the code view: the TextMate grammar did not colour our buffer in T-0129; the user decides between more TextMate work and a classifier of our own (which would amend ADR 0008). Engine diagnostics go to the Error List; a double-click goes to the line.

## Acceptance criteria

- [ ] Problems double-click to their line.
- [ ] After P-1 is decided: the code view is coloured in light and dark.
- [ ] Problems appear in the Error List while typing (after the render debounce) and disappear when fixed.
