---
id: T-0157
type: spike
phase: 21-polish
module: none
status: done
priority: high
depends-on: []
---

# T-0157: Plan templates and qualifiers

## Description

Requested by the user on 2026-12-22: plan how CSD shows and edits UML templates (generic types) and qualifiers. The result is a paper with options, not code; the decisions and tasks moved to phase 22 (T-0159).

What exists:

| Topic | Today |
|---|---|
| Templates | A generic type shows its parameters after its name, `Repository<T>` (csd-syntax 3). Constraints are kept in the text; they are drawn only as optional dependencies (`GenericConstraint`, 5.3). |
| Qualifiers | A dictionary member is drawn as a qualified association, with a small box `key : K` at the owner's end (5.1). The name is always `key`, and the multiplicity cannot be changed from the diagram. |

Questions for templates:

- Keep `Repository<T>`, or use UML's dashed parameter box at the corner of the class, or make it a setting?
- Are constraints shown (`T : IEntity`)?
- Is `class OrderRepository : Repository<Order>` a plain generalization as now, or labelled with its binding (`«bind» T → Order`)?
- Can type parameters and constraints be added, renamed and removed from the diagram?

Questions for qualifiers:

- Can the user name the qualifier (`sku : string`), and where is that kept: a new attribute?
- Which other shapes are qualified: `ILookup<K, V>`, `KeyedCollection<K, V>`, indexers, own types?
- Can a normal association be turned into a qualified one from the diagram, and back?
- Can the multiplicity of a qualified association be changed?

For both: SVG and Mermaid export, *Update from Code*, and whether the file format version changes.

## Acceptance criteria

- [x] The options are written down with pictures and a recommendation.
- [x] The user has decided where the work goes: a phase of its own (22).

Moved to [T-0159](T-0159-ask-template-and-qualifier-questions.md): the answers to the questions, the decision records and the implementation tasks.

## Notes

- 2026-12-22 (night mode): options with pictures and recommendations are in [22-templates-and-qualifiers-options.md](../plan/22-templates-and-qualifiers-options.md).
- 2026-12-22: the user made it a separate phase, [22](../plan/22-templates-and-qualifiers.md), whose first task asks the questions.
