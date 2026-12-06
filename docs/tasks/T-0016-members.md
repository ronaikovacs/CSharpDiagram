---
id: T-0016
type: task
phase: 03-module-model
module: Model
status: todo
priority: high
depends-on: [T-0015]
---

# T-0016: Members, type references, records and delegates

## Description

Fill `TypeDecl.Members`: fields (one per declarator), properties (accessors), methods, constructors, events (field-like and with accessors), indexers, operators, conversion operators, enum literals. `TypeRef` parsing for every member and parameter type (generics, nullable, arrays, tuples, qualified names). Member ids including the forms decided in D-02. Record and primary-constructor expansion (csd-syntax 3.5), the delegate `Invoke` member (D-08), doc summaries, and warning CSD0002 for bodies, expression bodies and initializers.

## Acceptance criteria

- [ ] One test per member kind for `Kind`, `Visibility`, `IsStatic`, `IsAbstract`, `Type`, `Parameters`, `Accessors` and `Id`.
- [ ] `TypeRef` tests: `int`, `string?`, `int?`, `T[]`, `int[,]`, `List<Order>`, `Dictionary<string, List<OrderLine>>`, `Shop.Data.IRepository<Order>`, `(int, string)`.
- [ ] Records: positional record, record struct, readonly record struct, class with primary constructor; explicit member of the same name suppresses the synthesized property.
- [ ] CSD0002 for a method body, an expression body, an accessor body and a field/property initializer; the member is still in the model.
- [ ] Operator, conversion, indexer, constructor and delegate ids as in diagram-contract 3.2.

## Notes

## Result
