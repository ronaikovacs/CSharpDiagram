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

Decisions Q5 and Q7. The association popup gets two fields, the qualifier's name and its type.

- Filling them in on a normal association turns `List<Product>` or `Product` into `Dictionary<string, Product>`; the type field suggests the types known in the file.
- Changing them on a qualified association rewrites `[Qualifier(…)]` and the key type.
- Clearing both turns it back: `Dictionary<string, Product>` and `Dictionary<string, List<Product>>` become `List<Product>`, and the attribute goes. A single `Product` that was converted therefore comes back as `List<Product>`; undo brings back the original.
- A type without a name is allowed: no attribute is written and the box says `key`. A name without a type is refused.
- Spec first: a new canvas edit (working name `setQualifier`) and the qualifier in `MemberSpec`.

## Acceptance criteria

- [ ] Adding, changing and removing work from the popup in both editors; together with a new name or multiplicity it is one undo step.
- [ ] A type that is not C#, or a name that is not an identifier, is refused with a message in the popup.
- [ ] Kind, route and notes of the line stay.
