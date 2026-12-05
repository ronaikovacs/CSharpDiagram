---
id: T-0012
type: task
phase: 02-module-contracts
module: Contracts
status: doing
priority: high
depends-on: [T-0011]
---

# T-0012: Diagram model records and the fixture round trip

## Description

Add the records of diagram-contract 4 (`DiagramModel`, `CanvasSize`, `Box`, `BoxHeader`, `TypeKind`, `Compartment`, `CompartmentKind`, `MemberLine`, `Edge`, `EdgeKind`, `Anchor`, `EdgeLabel`, `LabelRole`, `TextAnchor`, `Qualifier`, `Note`, `HiddenElement`) and the minimum needed to read the fixture: `RenderResult`, `Diagnostic`, `DiagnosticSeverity` (6.2, 6.3). Regenerate the TypeScript types.

## Acceptance criteria

- [ ] Every property of 4.1–4.3 exists with the spec's JSON name, type and optionality.
- [ ] `tests/fixtures/AbstractFactory.model.json` deserializes as `RenderResult` with `ContractJson.Options` and serializes back to the same JSON (compared as JSON, not as text).
- [ ] A test per enum checks the camelCase names, including `recordStruct` and `ownerMultiplicity`.
- [ ] On the TypeScript side, a Vitest test in `packages/contract/test` imports the fixture as `RenderResult` (typechecked) and checks a few values.
- [ ] Generated file up to date; all builds and tests pass.

## Notes

If the fixture does not match the spec, the fixture is fixed (it was hand-written in T-0008), not the records. Spec gaps go to the user.

## Result
