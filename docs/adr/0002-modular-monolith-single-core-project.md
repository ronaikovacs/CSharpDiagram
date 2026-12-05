# ADR 0002: Modular monolith in a single Csd.Core project

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The engine has several responsibilities (parsing, edge derivation and layout, text rewriting, conversion from code, export) that should stay separable and testable.

## Options

1. **Project per module** (`Csd.Contracts`, `Csd.Model`, …). Boundaries enforced by the compiler.
2. **One `Csd.Core` project, modules as namespaces**, boundaries enforced by architecture tests.
3. **No module structure.**

## Decision

Option 2 (chosen by the user). Modules are the namespaces `Csd.Core.Contracts`, `.Model`, `.Diagram`, `.Editing`, `.Conversion`, `.Export` and `.Service`. Allowed dependencies are listed in [architecture.md](../architecture.md#dependency-rules) and enforced by NetArchTest in `tests/Csd.ArchitectureTests`. Implementation details live in `<Module>.Internal` namespaces with `internal` visibility.

## Consequences

- Fewer projects, simpler build and packaging.
- `internal` does not separate modules inside one assembly; only the architecture tests do. They must run in CI and must be updated with every new module or dependency.
- Splitting into projects later is mechanical, because the namespaces already follow module boundaries.
