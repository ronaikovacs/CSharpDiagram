---
id: T-0100
type: task
phase: 14-renaming-and-constructors
module: editing
status: review
priority: high
depends-on: [T-0098, T-0099]
---

# T-0100: Engine: constructor specs, addMember / editMember for constructors

## Description

Constructors get a spec (access, parameters); `addMember` and `editMember` accept them (D-184).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [x] Instance constructors have a spec; static and primary constructors do not.
- [x] Add writes `access Name(…);` (no body, as diagram-contract 5.2 says; this criterion said `{ }`) in the member order of the spec; edit keeps body, initializer (`: base(…)`) and attributes.
- [x] Unit tests and golden cases.

## Notes

- Spec: instance constructors get `kind: constructor`, the type's name, access and parameters; static constructors and primary constructors have none.
- `memberKinds` lists `constructor` after `property` for classes (not static), structs and records (D-188: the form shows kinds in this order, the same as the compartment order of UML tools).
- Add: after the last constructor, otherwise above the first method (and its comments), otherwise at the end. A clash with another constructor, the primary constructor included, is refused.
- Edit: keeps the body (and the line break before it), the initializer, attributes, the doc comment, and per parameter name its modifiers, attributes and default. Kind changes to or from constructor are refused. Delete works for instance constructors.
- Methods now also keep the line break before their block body (it was replaced by a space before).
- Until T-0102 the canvas form offers *Constructor* without hiding the type field; the engine refuses a type, so nothing wrong is written.
- Review: blocker fixed (a static constructor shares its id with a parameterless instance constructor: lookups now take the instance one, and the clash check skips static constructors). Line breaks before `: base(…)` / `: this(…)` stay. Left as they are (minor, recorded): a comment between `)` and `{` is still dropped on edit (as before for methods); pointer parameter types are refused (existing type check); "above the first method" can land above a field on the same line or inside a `#region`; in a partial type only the first part is searched.
