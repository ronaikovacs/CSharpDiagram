# Templates and qualifiers: options (T-0157)

> Prepared on 2026-12-22 in night mode. **Decided on 2026-12-23**, all as recommended except Q3 (always); the decisions are in [phase 22](22-templates-and-qualifiers.md).

## Templates (generic types)

![Template options](../reports/img/2026-12-22-templates.svg)

| # | Question | Options | Recommended |
|---|---|---|---|
| Q1 | How is a generic type drawn? | A: `Repository<T>` as today. B: UML's dashed box. C: a file setting, A by default | **C.** C# readers know `<T>`; whoever needs UML notation can switch |
| Q2 | Are constraints shown? | Not in the box, as today (their types can be drawn as dependencies) / in the dashed box (`T : IEntity`) / also with `<T>`, as a line under the name | **In the dashed box only.** With `<T>` the box stays as compact as now |
| Q3 | Is the binding shown on the line to a generic base type? | No (as today; the line does not say `Order`) / `«bind» T → Order` | **Yes, together with the dashed box.** The line stays a generalization |
| Q4 | Edit type parameters and constraints in the diagram? | No, only in the text / a popup to add, rename and remove them | **Yes, as a second step.** A rename has to reach every use of `T` in the type |

## Qualifiers

![Qualifier options](../reports/img/2026-12-22-qualifiers.svg)

| # | Question | Options | Recommended |
|---|---|---|---|
| Q5 | Can the qualifier have a name? | Always `key` / a new attribute on the member, `[Qualifier("sku")]` | **The attribute**, also editable in the association popup |
| Q6 | Which types are qualified? | Dictionaries only, as today (the immutable ones and `SortedList` included) / also `ILookup<K, V>` (many per key) and frozen dictionaries / also indexers and own types | **Also lookups and frozen dictionaries.** Indexers and own types would need guessing |
| Q7 | Turn an association into a qualified one, and back? | No / fields for name and type in the association popup | **Yes:** `List<Product>` becomes `Dictionary<string, Product>`; clearing the fields turns it back |
| Q8 | Change the multiplicity of a qualified association? | No (as today) / `0..1` and `*` | **Yes:** `Dictionary<K, Product>` and `Dictionary<K, List<Product>>` |

## What it touches

- **File format:** one new attribute (`Qualifier`) and one new diagram setting. Existing files look the same, except for the binding label (Q3: always) and lookup and frozen dictionary members, which become lines (Q6). Older versions of CSD do not know the two and draw the file as today.
- **Contract:** the box gets its template parameters, the edge its binding label, and the association popup its qualifier fields.
- **SVG export** shows what the diagram shows. **Mermaid** has no template box, so generic types stay as they are. It has no qualifier either: the export already writes the qualifier into the line's label, so a name shows there.
- **Convert to Code** has to remove `Qualifier` and **Update from Code** has to keep `Qualifier`, like the other diagram attributes.

## Q9: when?

Decided by the user on 2026-12-22: **a phase of its own (22)**. Recommended: after the next release, in this order: qualifiers (Q5, Q6, Q8), converting (Q7), template display (Q1–Q3), template editing (Q4). Qualifiers come first because they are smaller and today's fixed `key` is the bigger gap.
