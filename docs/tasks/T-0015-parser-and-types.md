---
id: T-0015
type: task
phase: 03-module-model
module: Model
status: done
priority: high
depends-on: []
---

# T-0015: Parser, syntax diagnostics, types, usings and ids

## Description

Add Roslyn (`Microsoft.CodeAnalysis.CSharp` 5.12.0, as in spike T-0002) to `Csd.Core`. Implement `CsdParser.Parse` and the parts of `CsdModel` that do not need members or attributes: `UsingDirective`s, `TypeDecl` for every type kind (class, interface, struct, record, record struct, enum, delegate) in file-scoped, block and global namespaces, nested types, partial merging, modifiers and visibility defaults, type parameters, constraints, base types (`TypeRef`), doc summaries, type ids (diagram-contract 3.2) and source ranges. Report the parser's syntax errors; never compute semantic diagnostics. See the *Contract* section of [03-module-model.md](../plan/03-module-model.md).

## Acceptance criteria

- [x] Every type kind parses with the right `Kind`, `Visibility`, modifiers, type parameters and base types.
- [x] Ids match 3.2: namespaces, generic arity (`` Repository`1 ``), nested types (`Order.OrderState`), global namespace.
- [x] Partial parts merge into one `TypeDecl` (base types deduplicated, `Parts` in file order).
- [x] Syntax errors become `error` diagnostics with Roslyn's code and range; bodiless members, `Draw<T>` with a type parameter (CS8968) and `[diagram: …]` produce no diagnostic.
- [x] `Source` ranges cover the declaration including attribute lists, excluding doc comments.
- [x] Architecture tests still pass; `Csd.Core` references Roslyn only from Model so far.

## Notes

## Result

- `CsdParser.Parse` → `Model.Internal.ModelBuilder`: `TypeCollector` (a `CSharpSyntaxWalker`) collects type parts and usings; parts merge by id.
- `TypeRefParser`: arrays as `Name "[]"` with the element as argument, tuples `"(,)"`, pointers `"*"`; `Text` keeps one space only between two words. Phase doc updated.
- Only parser errors become diagnostics (Roslyn code, invariant message).
- New architecture test: Contracts, Diagram, Export and Service do not use Roslyn.
- Tests: `tests/Csd.Core.Tests/Model/TypeParsingTests.cs`, `TypeRefTests.cs`.
- Review fixes: nested types in an interface default to public; constraints merge across parts; known `TypeRef` limit for `Outer<int>.Inner<T>` documented in `TypeRefParser`.
