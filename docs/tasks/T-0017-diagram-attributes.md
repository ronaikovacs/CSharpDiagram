---
id: T-0017
type: task
phase: 03-module-model
module: Model
status: done
priority: high
depends-on: [T-0016]
---

# T-0017: Diagram attributes: recognition, arguments, placement, file settings

## Description

Recognise diagram attributes (csd-syntax 4.1), parse their arguments into the typed `DiagramAttribute` records (4.2, incl. the generic and string type-level forms, named and optional arguments, enum members such as `Side.Top`, flag combinations with `|`, negative numbers, `nameof`), attach them to types, members, nested types and parameters, collect `[diagram: …]` lists into `FileSettings` (2), and add `DiagramAttributeCatalog`. Diagnostics of this task: CSD0001, CSD0004, CSD0005, CSD0006.

## Acceptance criteria

- [x] Each attribute of 4.2 has a test with its valid forms (positional, named, defaults; qualified, aliased, `Attribute` suffix).
- [x] Without `using Csd;`, unqualified `[Hide]` is ignored silently; `[Csd.Hide]` still works; `[Csd.Unknown]` gives CSD0004.
- [x] Type-level `Draw<IRepository<Order>>(30, 80)` and `Draw("IRepository<Order>", 30, 80)` give the same `Target`; `Draw(nameof(X), 40)` too; member `Draw(40, -60, 30)` has no target.
- [x] `[diagram: …]` before the first namespace or type → file-level; in any other place → CSD0001 and ignored.
- [x] Wrong placement → CSD0005 and `Invalid`; wrong arguments → CSD0006 and `Invalid`.
- [x] `FileSettings` values: last wins; `Lists` holds the file-level lists.

## Notes

## Result

- Public: `DiagramAttribute` nested records, `DiagramAttributeCatalog` / `DiagramAttributeInfo`, `AttributePlacement`, `DependencySource`, `AssociationKind`.
- Internal: `AttributeReader` (recognition 4.1, placement, CSD0004/5/6), `AttributeArguments` (positional/named binding, literals, enums, flags, targets), `FileSettingsReader` (CSD0001, last wins).
- Decisions D-15..D-18 (phase doc).
- Tests: `DiagramAttributeTests`.
- Review fixes: unknown named arguments on `Draw`/`Include`/`Exclude`, named `target:`, `D::X` aliases, `Csd.Foo.Bar` → CSD0004. Known limits (documented): usings matched by namespace name; parameter attributes of a dropped synthesized constructor are still checked.
