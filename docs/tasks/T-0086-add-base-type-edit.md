---
id: T-0086
type: task
phase: 12-adding-members
module: editing
status: review
priority: medium
depends-on: [T-0082]
---

# T-0086: Engine: addBaseType

## Description

Add a base type or interface to a type's base list (D-152).

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] A class base only when the type has none (and comes first in the list); never on a struct, enum, static class or interface for a class base.
- [x] Interfaces on classes, structs, records and interfaces; no duplicates; no cycles.
- [x] Unit tests and golden edit cases.

## Notes

- `AddBaseTypeHandler`: checks (D-152, plus a struct as base), cycles through resolved base lists, then writes the name relative to the box's namespace with containers and type parameters; if the short name would resolve elsewhere, `global::` + full name.
- Written into the first part with a base list (else the first part): a class base first, an interface last, or a new ` : Name` after the type parameters / record parameters, before constraints.
- `TypeResolver` moved from `Diagram.Internal` to a public `Model` type so Editing can resolve base names (D-165).
