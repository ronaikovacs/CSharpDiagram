---
id: T-0065
type: bug
phase: 99-maintenance
module: diagram
status: review
priority: high
depends-on: [T-0064]
---

# T-0065: Drawn route ending inside the box

## Description

Reported by the user on 2026-12-08: the IGuiFactory → IButton dependency showed a second end at IButton. Its `Draw(283)` ended half a unit inside IButton's left side, so the router left the box and came back in, drawing a small hook.

## Acceptance criteria

- [x] D-95.
- [x] A drawn route whose last segment runs through the fixed side into the target box ends on that side; tested for under a unit and several units.
- [x] The user's saved test file renders the dependency as one straight segment.
