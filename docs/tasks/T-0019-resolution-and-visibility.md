---
id: T-0019
type: task
phase: 04-module-diagram
module: Diagram
status: done
priority: high
depends-on: []
---

# T-0019: Diagram contract types, type resolution and visibility

## Description

Add the public entry `DiagramBuilder.Build` (returning an empty-geometry `DiagramResult` at first), `DiagramResult`, `EdgeOrigin`. Implement `TypeResolver` (csd-syntax 4.4 *Matching*: usings incl. aliases, enclosing namespaces, nested types, generic arity; unresolved names compared as written) and `VisibilityResolver` (4.5 `Hide` / `Show`, nested types, members), the `hidden` list of the `DiagramModel`, and CSD0104. See the *Contract* section of [04-module-diagram.md](../plan/04-module-diagram.md).

## Acceptance criteria

- [x] `TypeResolver` tests: simple, qualified, alias-qualified, `using` in an enclosing namespace, nested (`Order.OrderState` and `OrderState` from inside `Order`), generic (`IRepository<Order>` → `` IRepository`1 ``), not declared → null.
- [x] Visibility tests for every case in csd-syntax 4.5, incl. the `[Hide]` / `[Show]` example and `Show` where nothing is hidden.
- [x] `hidden` lists hidden types and members with display names (`Order.Snapshot`).
- [x] CSD0104 for `Show` on a member of a hidden type.
- [x] Architecture tests: Diagram uses no Roslyn.

## Notes

## Result

- Public: `DiagramBuilder.Build`, `DiagramResult`, `EdgeOrigin` (title, canvas and hidden list filled; geometry follows in later tasks).
- `TypeResolver`: global, aliases (namespace and type), nested chain, enclosing namespaces, usings in scope, generic arity.
- `VisibilityResolver`: nearest `Hide`/`Show` wins, last one on an element wins; CSD0104.
- Decisions D-24 (attribute `Source` range in Model), D-25 (hidden list).
- Tests: `TypeResolverTests`, `VisibilityTests`.
- Review fixes: C# lookup order level by level (nested, namespace, then that level's aliases and usings), `using static`, generic aliases; a test that every attribute has its `Source`. Lenient approximations documented in `TypeResolver`.
