---
id: T-0081
type: task
phase: 11-diagram-authoring
module: model
status: review
priority: medium
depends-on: [T-0069]
---

# T-0081: Format 0.2: no multiplicity arguments, no Label text

## Description

The user's decision on 2026-12-09 (D-108): a member's name and C# type are the only source of its role name and multiplicity. In format 0.2 the multiplicity arguments of `Association` / `Aggregation` / `Composition` and the text argument of `Label` are no longer available. The kinds stay as markers without arguments; `Label` keeps only the position.

See [phase 11](../plan/11-diagram-authoring.md).

## Acceptance criteria

- [x] csd-syntax describes format 0.2 (attribute tables, 4.3, version notes); 0.1 files are still read.
- [x] In a 0.2 file the removed arguments give a warning and are ignored; *Create .csd* writes `Version("0.2")`.
- [x] `FormatVersion.Supported` and the fixtures updated; parser and diagnostics tests.
- [x] Whether canvas edits upgrade a 0.1 file is decided and documented (app-decisions: edits never change `Version` today).

## Notes

- `FormatVersion.Current` is 0.2; 0.1 and 0.2 are read. A file without `Version` is read as 0.2.
- `AttributeReader.Format` is set from the file settings before members are read. In 0.2: multiplicity arguments and the `Label` text give CSD0014 and are ignored; `Label(x, y)` is the 0.2 form.
- Edits follow the file's format: `moveLabel` writes `Label(x, y)` in 0.2 and `Label("text", x, y)` in 0.1; rename touches a `Label` only in 0.1.
- Edits never change `Version` (app-decisions): a 0.1 file stays 0.1. `examples/AbstractFactory` stays 0.1 on purpose, so 0.1 reading keeps a fixture.
