---
id: T-0124
type: task
phase: 18-public-release
module: ci
status: review
priority: medium
depends-on: []
---

# T-0124: Extension tests on Windows and macOS

## Description

Run the extension integration tests on Ubuntu, Windows and macOS in CI.

## Acceptance criteria

- [x] CI green on all three systems.

## Notes

- Matrix `ubuntu-latest`, `windows-latest`, `macos-latest`; `xvfb-run` only on Linux. The Ubuntu job keeps the check name *Extension integration tests*, so branch protection still matches; the others are named with the system. Green on all three on the first run (PR #115).
