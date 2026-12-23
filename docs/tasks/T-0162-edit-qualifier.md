---
id: T-0162
type: task
phase: 22-templates-and-qualifiers
module: contracts, editing, canvas
status: review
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
- A type without a name is allowed: a single one says `key`, a part of a tuple `Item1`, `Item2`. A name without a type is refused.
- Spec first: a new canvas edit (working name `setQualifier`) and the qualifier in `MemberSpec`.

## Acceptance criteria

- [x] Adding, changing and removing work from the popup in both editors; together with a new name or multiplicity it is one undo step.
- [x] One, two and three qualifiers can be made, renamed and removed again.
- [x] A type that is not C#, a name that is not an identifier, or the same name twice is refused with a message in the popup.
- [x] Kind, route and notes of the line stay.

## Notes

- D-229: the edit is `setQualifier`, and the model lists the qualifiers in `edge.qualifier.parts`, not in `MemberSpec`: the member form does not change.
- D-230: removing the last qualifier gives the dictionary's value type when that is an array, a collection or a dictionary, otherwise `List<V>`, for every kind of dictionary and for `ILookup`. Adding one to any collection or array gives `Dictionary<K, T>` with one value per key; `*` can be picked in the same popup.
- D-231: the diamond of an aggregation or composition now stands beyond the qualifier box. It was hidden under the box before.
- A double-click on the qualifier box opens the popup too. A name that is a C# keyword is written as `@class` in a tuple.
- Tried with the real engine in the browser: add, change, a refused name (the message shows in the popup), remove.
