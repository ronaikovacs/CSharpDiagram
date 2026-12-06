---
id: T-0016
type: task
phase: 03-module-model
module: Model
status: done
priority: high
depends-on: [T-0015]
---

# T-0016: Members, type references, records and delegates

## Description

Fill `TypeDecl.Members`: fields (one per declarator), properties (accessors), methods, constructors, events (field-like and with accessors), indexers, operators, conversion operators, enum literals. `TypeRef` parsing for every member and parameter type (generics, nullable, arrays, tuples, qualified names). Member ids including the forms decided in D-02. Record and primary-constructor expansion (csd-syntax 3.5), the delegate `Invoke` member (D-08), doc summaries, and warning CSD0002 for bodies, expression bodies and initializers.

## Acceptance criteria

- [x] One test per member kind for `Kind`, `Visibility`, `IsStatic`, `IsAbstract`, `Type`, `Parameters`, `Accessors` and `Id`.
- [x] `TypeRef` tests: `int`, `string?`, `int?`, `T[]`, `int[,]`, `List<Order>`, `Dictionary<string, List<OrderLine>>`, `Shop.Data.IRepository<Order>`, `(int, string)`.
- [x] Records: positional record, record struct, readonly record struct, class with primary constructor; explicit member of the same name suppresses the synthesized property.
- [x] CSD0002 for a method body, an expression body, an accessor body and a field/property initializer; the member is still in the model.
- [x] Operator, conversion, indexer, constructor and delegate ids as in diagram-contract 3.2.

## Notes

## Result

- `Model.Internal.MemberReader` reads every member kind; ids per diagram-contract 3.2 (D-02).
- Records and primary constructors expanded (csd-syntax 3.5); delegate `Invoke` (D-08).
- CSD0002 on bodies, expression bodies, accessor bodies, initializers and constructor initializers; the member stays.
- Decisions D-10..D-14 (phase doc decision table).
- Tests: `MemberParsingTests`, `RecordTests`, `ImplementationWarningTests`, `TypeRefTests.MemberAndParameterTypes`.
- Review fixes: declarator `Syntax` per field, checked conversions, `readonly` across partial record structs; more tests.
