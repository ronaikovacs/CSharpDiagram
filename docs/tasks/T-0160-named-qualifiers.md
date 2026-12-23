---
id: T-0160
type: task
phase: 22-templates-and-qualifiers
module: contracts, model, diagram, conversion, export, canvas
status: review
priority: high
depends-on: [T-0159]
---

# T-0160: Named qualifiers, lookups and frozen dictionaries

## Description

Decisions Q5 and Q6. The qualifier box gets a name from a new member attribute, and more types are qualified.

- `[Qualifier("sku")] Dictionary<string, Product> Products` is drawn with `sku : string`; without the attribute the box says `key : string`, as today.
- **Several qualifiers** (asked for by the user on 2026-12-23): a tuple key gives one line per part, with the names from the type. `Dictionary<(string idA, int idB), OtherType>` is drawn with `idA : string` and `idB : int` in one qualifier box.
  - The names in the tuple are used, so no attribute is needed. Parts without a name can be named in order with `[Qualifier("idA", "idB")]`; otherwise they show as `Item1`, `Item2`, as in C#. A name written in the tuple wins over the attribute (warning).
  - `TypeRef` drops the element names today; the model has to keep them.
- `ILookup<K, V>` is a qualified association with multiplicity `*`; `FrozenDictionary<K, V>` one like the other dictionaries.
- Spec first: `Qualifier` in csd-syntax 4.2, the types in 5.1. The table there also misses types the code already reads (`SortedList`, the immutable dictionaries).

## Acceptance criteria

- [x] csd-syntax describes the attribute and all qualified types.
- [x] The name shows in the diagram, the SVG and the Mermaid label.
- [x] A tuple key shows one line per part in the diagram and the SVG, and all parts in the Mermaid label; the box and the line's labels do not overlap.
- [x] An invalid or empty name, `Qualifier` on a member that is not qualified, and a number of names that does not fit the key, give a warning; the diagram is still drawn.
- [x] *Convert to Code* removes the attribute, *Update from Code* keeps it, and both code views colour it like the other diagram attributes.
- [x] Existing files are drawn as before, except that a tuple key gives one line per part instead of one line for the whole tuple, and that `ILookup` and `FrozenDictionary` members, listed in the box today, become lines when their value type is in the diagram.

## Notes

- D-224: a tuple key and `Qualifier` are matched by position. The number of names has to equal the number of parts, otherwise the attribute is ignored (CSD0107).
- D-225: `Qualifier` on a member without a key warns (CSD0106); on a dictionary that has no line in this diagram it does not.
- D-226: the contract's `qualifier.text` is now `qualifier.lines`, one entry per qualifier. Engine and canvas always ship together.
