---
id: T-0081
type: task
phase: 11-diagram-authoring
module: model
status: todo
priority: medium
depends-on: [T-0069]
---

# T-0081: Format 0.2: no multiplicity arguments, no Label text

## Description

The user's decision on 2026-12-09 (D-108): a member's name and C# type are the only source of its role name and multiplicity. In format 0.2 the multiplicity arguments of `Association` / `Aggregation` / `Composition` and the text argument of `Label` are no longer available. The kinds stay as markers without arguments; `Label` keeps only the position.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [ ] csd-syntax describes format 0.2 (attribute tables, 4.3, version notes); 0.1 files are still read.
- [ ] In a 0.2 file the removed arguments give a warning and are ignored; *Create .csd* writes `Version("0.2")`.
- [ ] `FormatVersion.Supported` and the fixtures updated; parser and diagnostics tests.
- [ ] Whether canvas edits upgrade a 0.1 file is decided and documented (app-decisions: edits never change `Version` today).
