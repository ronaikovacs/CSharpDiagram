---
id: T-0066
type: bug
phase: 99-maintenance
module: diagram
status: review
priority: high
depends-on: [T-0065]
---

# T-0066: Drawn route touching a fixed side off its position

## Description

Reported by the user on 2026-12-08: the straight ApplicationConfigurator → Application line showed a second end after ApplicationConfigurator was moved. Its `Draw(76)` still reached Application's bottom side, but about one unit beside the fixed `To` position, so the router turned back to its stub and came in again.

## Acceptance criteria

- [x] D-96.
- [x] A drawn route on, or within the stub of, a fixed `To` side goes straight in where it meets the side; tested on the side and 5 units short.
- [x] Free ends keep the one-unit rule; existing reroute and golden tests unchanged.
- [x] The user's saved test file renders the line as one straight segment.
