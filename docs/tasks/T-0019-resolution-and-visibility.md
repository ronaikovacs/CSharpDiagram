---
id: T-0019
type: task
phase: 04-module-diagram
module: Diagram
status: todo
priority: high
depends-on: []
---

# T-0019: Diagram contract types, type resolution and visibility

## Description

Add the public entry `DiagramBuilder.Build` (returning an empty-geometry `DiagramResult` at first), `DiagramResult`, `EdgeOrigin`. Implement `TypeResolver` (csd-syntax 4.4 *Matching*: usings incl. aliases, enclosing namespaces, nested types, generic arity; unresolved names compared as written) and `VisibilityResolver` (4.5 `Hide` / `Show`, nested types, members), the `hidden` list of the `DiagramModel`, and CSD0104. See the *Contract* section of [04-module-diagram.md](../plan/04-module-diagram.md).

## Acceptance criteria

- [ ] `TypeResolver` tests: simple, qualified, alias-qualified, `using` in an enclosing namespace, nested (`Order.OrderState` and `OrderState` from inside `Order`), generic (`IRepository<Order>` → `` IRepository`1 ``), not declared → null.
- [ ] Visibility tests for every case in csd-syntax 4.5, incl. the `[Hide]` / `[Show]` example and `Show` where nothing is hidden.
- [ ] `hidden` lists hidden types and members with display names (`Order.Snapshot`).
- [ ] CSD0104 for `Show` on a member of a hidden type.
- [ ] Architecture tests: Diagram uses no Roslyn.

## Notes

## Result
