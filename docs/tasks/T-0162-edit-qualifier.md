---
id: T-0162
type: task
phase: 22-templates-and-qualifiers
module: contracts, editing, canvas
status: todo
priority: medium
depends-on: [T-0161]
---

# T-0162: Add, change and remove a qualifier in the association popup

## Description

Decisions Q5 and Q7. The association popup gets a list of qualifiers, each with a name and a type, with buttons to add and remove one.

- One qualifier writes a plain key type and `[Qualifier("sku")]`; two or more write a tuple with the names in it, `Dictionary<(string idA, int idB), Product>`, and no attribute. Going from one to several, or back, moves the name accordingly.
- Adding one on a normal association turns `List<Product>` or `Product` into `Dictionary<string, Product>`; the type field suggests the types known in the file.
- Changing them on a qualified association rewrites `[Qualifier(…)]` and the key type.
- Removing the last one turns it back: `Dictionary<string, Product>` and `Dictionary<string, List<Product>>` become `List<Product>`, and the attribute goes. A single `Product` that was converted therefore comes back as `List<Product>`; undo brings back the original.
- To settle in the spec first: what the other dictionary types and `ILookup` become when the last qualifier is removed, and what an array or a `HashSet<T>` becomes when one is added.
- A type without a name is allowed: a single one says `key`, a part of a tuple `Item1`, `Item2`. A name without a type is refused.
- Spec first: a new canvas edit (working name `setQualifier`) and the qualifier in `MemberSpec`.

## Acceptance criteria

- [ ] Adding, changing and removing work from the popup in both editors; together with a new name or multiplicity it is one undo step.
- [ ] One, two and three qualifiers can be made, renamed and removed again.
- [ ] A type that is not C#, a name that is not an identifier, or the same name twice is refused with a message in the popup.
- [ ] Kind, route and notes of the line stay.
