---
id: T-0020
type: task
phase: 04-module-diagram
module: Diagram
status: todo
priority: high
depends-on: [T-0019]
---

# T-0020: Edge derivation

## Description

`EdgeDeriver`: generalization and realization from base lists (class vs interface target; unresolved base: no edge), nesting edges (5.4, `NoEdge` on nested types), associations from fields and properties (unwrapping of `T?`, arrays, collections, dictionaries with qualifier; multiplicities; `Association` / `Aggregation` / `Composition` with overrides; `NoEdge`), dependencies by `DependencySource` with the hierarchical `ShowDependencies` / `HideDependencies` (5.3, nearest wins, per source), and the edge rules (one dependency per pair, none where another edge is drawn, none to self, both ends declared and visible). Edge ids (diagram-contract 3.2), `EdgeOrigin`s, and CSD0101–CSD0103.

## Acceptance criteria

- [ ] One test per row of the 5.1 table and per rule of 5.2–5.4.
- [ ] The 5.3 example gives exactly the edges its comments describe.
- [ ] Edge ids and origins match 3.2 (`realization:Shop.Orders.Order->IAggregateRoot`, `composition:…::Lines`, `nesting:…`).
- [ ] CSD0101, CSD0102, CSD0103 with positive and negative cases.
- [ ] Edges of the AbstractFactory fixture: same ids, kinds, sources and targets as `AbstractFactory.model.json`.

## Notes

## Result
