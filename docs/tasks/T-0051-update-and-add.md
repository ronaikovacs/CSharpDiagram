---
id: T-0051
type: task
phase: 09-module-conversion
module: conversion
status: review
priority: high
depends-on: [T-0050]
---

# T-0051: `CsdUpdater`: add types and update from code (6.2)

## Description

`CsdUpdater.AddTypes` (D-72) and `CsdUpdater.Update` (D-71, D-74) on the parsed `.csd`. See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [x] Matched types and members keep all their attribute lists; signatures come from the code.
- [x] New members go to the end of the first part; removed members and types disappear with their attributes; type-level edge attributes pointing at removed types are removed.
- [x] Add: types already present are unchanged; an `Include` is added for types outside the patterns.
- [x] The result is one minimal edit; the edited text parses without new syntax errors.

## Notes

- 2026-12-07: `Conversion/CsdUpdater.cs` (`AddTypes`, `Update`); internals `Merger` (6.2 on the parsed `.csd`; the code side is `TypeWriter`'s text parsed with `CsdParser`, so ids match), `Placement` (new types per namespace, file-scoped → block, usings, `Include`), `Splice` (non-overlapping replacements, keeps `\r\n`), `TextDiff` (one minimal edit), `Syntax` (positions, doc comments, reindent).
- 15 tests in `tests/Csd.Core.Tests/Conversion/UpdateTests.cs`; the AbstractFactory example is up to date with its own code (no edit).
- D-71 refined while testing: a file without `Include` updates the diagram's types but removes none (otherwise every hand-drawn type would go).
- Diagram attributes need `using Csd;` (csd-syntax 4.1); `AddUsings` never adds it (only the code's usings).
- Limits: a positional record written by hand in the `.csd` is replaced whole from the code (its member attributes go); enum bodies are rewritten (literal attributes kept by name); `Exclude` of a single nested type is not applied in an update.
