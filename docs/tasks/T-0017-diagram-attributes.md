---
id: T-0017
type: task
phase: 03-module-model
module: Model
status: todo
priority: high
depends-on: [T-0016]
---

# T-0017: Diagram attributes: recognition, arguments, placement, file settings

## Description

Recognise diagram attributes (csd-syntax 4.1), parse their arguments into the typed `DiagramAttribute` records (4.2, incl. the generic and string type-level forms, named and optional arguments, enum members such as `Side.Top`, flag combinations with `|`, negative numbers, `nameof`), attach them to types, members, nested types and parameters, collect `[diagram: …]` lists into `FileSettings` (2), and add `DiagramAttributeCatalog`. Diagnostics of this task: CSD0001, CSD0004, CSD0005, CSD0006.

## Acceptance criteria

- [ ] Each attribute of 4.2 has a test with its valid forms (positional, named, defaults; qualified, aliased, `Attribute` suffix).
- [ ] Without `using Csd;`, unqualified `[Hide]` is ignored silently; `[Csd.Hide]` still works; `[Csd.Unknown]` gives CSD0004.
- [ ] Type-level `Draw<IRepository<Order>>(30, 80)` and `Draw("IRepository<Order>", 30, 80)` give the same `Target`; `Draw(nameof(X), 40)` too; member `Draw(40, -60, 30)` has no target.
- [ ] `[diagram: …]` before the first namespace or type → file-level; in any other place → CSD0001 and ignored.
- [ ] Wrong placement → CSD0005 and `Invalid`; wrong arguments → CSD0006 and `Invalid`.
- [ ] `FileSettings` values: last wins; `Lists` holds the file-level lists.

## Notes

## Result
