---
id: T-0050
type: task
phase: 09-module-conversion
module: conversion
status: review
priority: high
depends-on: [T-0049]
---

# T-0050: `CsdGenerator`: create a `.csd` from code (6.1)

## Description

`CsdGenerator.Create`: read the sources, merge partials, strip (6.1 step 3, D-76), expand records and primary constructors (3.5), write the file (D-75). See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [x] *Create* on `examples/AbstractFactory/AbstractFactory.cs` gives a `.csd` with the same types, members and doc comments as the example (golden file `tests/fixtures/conversion/AbstractFactory.created.csd`).
- [x] The created text parses without diagnostics.
- [x] Unit tests: partials across files, records (class, struct, readonly struct), primary constructor of a class, nested types, enums, delegates, operators, indexers, events, expression bodies, initializers, real attributes, global namespace, several namespaces, syntax errors in a source, duplicate types.

## Notes

- 2026-12-07: `Conversion/CsdGenerator.cs`; internals `CodeReader` (parse, merge partials by id, usings), `Stripper` (`CSharpSyntaxRewriter`: bodies, initializers, attributes, trivia, `async`/`partial`/`extern`, destructors), `TypeWriter` (header, members, records 3.5, nested types, blank lines D-75), `CsdWriter` (file), `TypeFilter` (patterns, used from T-0051), `ConversionDiagnostics` (CSD0200-0204).
- Golden file `tests/fixtures/conversion/AbstractFactory.created.csd` (regenerate with `CSD_UPDATE_GOLDEN=1`). It has the same text as the example minus the diagram attributes and comments; the test compares types, members (ids, visibility, static) and doc comments with the example.
- 9 unit tests in `tests/Csd.Core.Tests/Conversion/CreateTests.cs`.
- Destructors are dropped (csd-syntax 3.2 has no destructors). A conversion operator is written `implicit operator int (C c)` (Roslyn's normal form); the member id is the same.
