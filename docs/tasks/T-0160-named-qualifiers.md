---
id: T-0160
type: task
phase: 22-templates-and-qualifiers
module: contracts, model, diagram, conversion, export
status: todo
priority: high
depends-on: [T-0159]
---

# T-0160: Named qualifiers, lookups and frozen dictionaries

## Description

Decisions Q5 and Q6. The qualifier box gets a name from a new member attribute, and more types are qualified.

- `[Qualifier("sku")] Dictionary<string, Product> Products` is drawn with `sku : string`; without the attribute the box says `key : string`, as today.
- `ILookup<K, V>` is a qualified association with multiplicity `*`; `FrozenDictionary<K, V>` one like the other dictionaries.
- Spec first: `Qualifier` in csd-syntax 4.2, the types in 5.1. The table there also misses types the code already reads (`SortedList`, the immutable dictionaries).

## Acceptance criteria

- [ ] csd-syntax describes the attribute and all qualified types.
- [ ] The name shows in the diagram, the SVG and the Mermaid label.
- [ ] An invalid or empty name, and `Qualifier` on a member that is not qualified, give a warning; the diagram is still drawn.
- [ ] *Convert to Code* removes the attribute, *Update from Code* keeps it, and both code views colour it like the other diagram attributes.
- [ ] Existing files are drawn as before, except that `ILookup` and `FrozenDictionary` members, listed in the box today, become lines when their value type is in the diagram.
