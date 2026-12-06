---
id: T-0015
type: task
phase: 03-module-model
module: Model
status: todo
priority: high
depends-on: []
---

# T-0015: Parser, syntax diagnostics, types, usings and ids

## Description

Add Roslyn (`Microsoft.CodeAnalysis.CSharp` 5.12.0, as in spike T-0002) to `Csd.Core`. Implement `CsdParser.Parse` and the parts of `CsdModel` that do not need members or attributes: `UsingDirective`s, `TypeDecl` for every type kind (class, interface, struct, record, record struct, enum, delegate) in file-scoped, block and global namespaces, nested types, partial merging, modifiers and visibility defaults, type parameters, constraints, base types (`TypeRef`), doc summaries, type ids (diagram-contract 3.2) and source ranges. Report the parser's syntax errors; never compute semantic diagnostics. See the *Contract* section of [03-module-model.md](../plan/03-module-model.md).

## Acceptance criteria

- [ ] Every type kind parses with the right `Kind`, `Visibility`, modifiers, type parameters and base types.
- [ ] Ids match 3.2: namespaces, generic arity (`` Repository`1 ``), nested types (`Order.OrderState`), global namespace.
- [ ] Partial parts merge into one `TypeDecl` (base types deduplicated, `Parts` in file order).
- [ ] Syntax errors become `error` diagnostics with Roslyn's code and range; bodiless members, `Draw<T>` with a type parameter (CS8968) and `[diagram: …]` produce no diagnostic.
- [ ] `Source` ranges cover the declaration including attribute lists, excluding doc comments.
- [ ] Architecture tests still pass; `Csd.Core` references Roslyn only from Model so far.

## Notes

## Result
