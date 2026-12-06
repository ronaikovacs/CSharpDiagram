---
id: T-0020
type: task
phase: 04-module-diagram
module: Diagram
status: done
priority: high
depends-on: [T-0019]
---

# T-0020: Edge derivation

## Description

`EdgeDeriver`: generalization and realization from base lists (class vs interface target; unresolved base: no edge), nesting edges (5.4, `NoEdge` on nested types), associations from fields and properties (unwrapping of `T?`, arrays, collections, dictionaries with qualifier; multiplicities; `Association` / `Aggregation` / `Composition` with overrides; `NoEdge`), dependencies by `DependencySource` with the hierarchical `ShowDependencies` / `HideDependencies` (5.3, nearest wins, per source), and the edge rules (one dependency per pair, none where another edge is drawn, none to self, both ends declared and visible). Edge ids (diagram-contract 3.2), `EdgeOrigin`s, and CSD0101–CSD0103.

## Acceptance criteria

- [x] One test per row of the 5.1 table and per rule of 5.2–5.4.
- [x] The 5.3 example gives exactly the edges its comments describe.
- [x] Edge ids and origins match 3.2 (`realization:Shop.Orders.Order->IAggregateRoot`, `composition:…::Lines`, `nesting:…`).
- [x] CSD0101, CSD0102, CSD0103 with positive and negative cases.
- [x] Edges of the AbstractFactory fixture: same ids, kinds, sources and targets as `AbstractFactory.model.json`.

## Notes

## Result

- `EdgeDeriver` (+ `TypeShapes` for unwrapping, `DerivedEdge`, `Symbols`): all edge kinds, ids, origins, hierarchical dependency settings, type-level route matching by structural key (id + argument keys), CSD0100–CSD0103.
- The pipeline emits edges without geometry until T-0023.
- Decisions D-26..D-28.
- Tests: `EdgeDerivationTests` (incl. the 5.3 example and the fixture's 12 edges).
- Review fixes (2 blocking): CSD0101 for route attributes on a nested type without nesting edge; hidden types/members keep their dependency targets known (no false CSD0102). Also: dependency routes match by target type, keys of unresolved generics use argument keys, undeclared targets are unknown, D-29.
