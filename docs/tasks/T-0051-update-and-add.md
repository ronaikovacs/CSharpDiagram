---
id: T-0051
type: task
phase: 09-module-conversion
module: conversion
status: todo
priority: high
depends-on: [T-0050]
---

# T-0051: `CsdUpdater`: add types and update from code (6.2)

## Description

`CsdUpdater.AddTypes` (D-72) and `CsdUpdater.Update` (D-71, D-74) on the parsed `.csd`. See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [ ] Matched types and members keep all their attribute lists; signatures come from the code.
- [ ] New members go to the end of the first part; removed members and types disappear with their attributes; type-level edge attributes pointing at removed types are removed.
- [ ] Add: types already present are unchanged; an `Include` is added for types outside the patterns.
- [ ] The result is one minimal edit; the edited text parses without new syntax errors.

## Notes
