---
id: T-0100
type: task
phase: 14-renaming-and-constructors
module: editing
status: todo
priority: high
depends-on: [T-0098, T-0099]
---

# T-0100: Engine: constructor specs, addMember / editMember for constructors

## Description

Constructors get a spec (access, parameters); `addMember` and `editMember` accept them (D-184).

See [phase 14](../plan/14-renaming-and-constructors.md).

## Acceptance criteria

- [ ] Instance constructors have a spec; static and primary constructors do not.
- [ ] Add writes `public Name(…) { }` in the member order of the spec; edit keeps body, initializer (`: base(…)`) and attributes.
- [ ] Unit tests and golden cases.
