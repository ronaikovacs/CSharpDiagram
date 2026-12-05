---
id: T-0012
type: task
phase: 02-module-contracts
module: Contracts
status: review
priority: high
depends-on: [T-0011]
---

# T-0012: Diagram model records and the fixture round trip

## Description

Add the records of diagram-contract 4 (`DiagramModel`, `CanvasSize`, `Box`, `BoxHeader`, `TypeKind`, `Compartment`, `CompartmentKind`, `MemberLine`, `Edge`, `EdgeKind`, `Anchor`, `EdgeLabel`, `LabelRole`, `TextAnchor`, `Qualifier`, `Note`, `HiddenElement`) and the minimum needed to read the fixture: `RenderResult`, `Diagnostic`, `DiagnosticSeverity` (6.2, 6.3). Regenerate the TypeScript types.

## Acceptance criteria

- [x] Every property of 4.1–4.3 exists with the spec's JSON name, type and optionality.
- [x] `tests/fixtures/AbstractFactory.model.json` deserializes as `RenderResult` with `ContractJson.Options` and serializes back to the same JSON (compared as JSON, not as text).
- [x] A test per enum checks the camelCase names, including `recordStruct` and `ownerMultiplicity`.
- [x] On the TypeScript side, a Vitest test in `packages/contract/test` imports the fixture as `RenderResult` (typechecked) and checks a few values.
- [x] Generated file up to date; all builds and tests pass.

## Notes

If the fixture does not match the spec, the fixture is fixed (it was hand-written in T-0008), not the records. Spec gaps go to the user.

- The fixture matched the records on the first run; no fixture or spec change was needed.
- **TypeScript check:** JSON imports widen string literals, so `fixture.test.ts` assigns the fixture to `Widen<RenderResult>` (literal unions widened to `string`).
  - Caught at compile time: missing required properties and wrong primitive or structural types. Checked by renaming `positioned` in one box, which failed `tsc`.
  - Caught by the C# round trip instead: extra or misnamed optional properties and wrong enum values (`UnmappedMemberHandling.Disallow`, `JsonNode.DeepEquals`).
- **Review** by a separate reviewer agent, 2026-12-05. It compared every record with spec sections 4, 6.2 and 6.3, including the int/double choices, and found nothing blocking. Fixed:
  - The `DiagramModel.Notes` doc now says notes come from `Note(…)` attributes.
  - The comment on the TS test's coverage was corrected.
  - `Fixtures.Path` was renamed to `PathOf`.
  - An unneeded type annotation was dropped.

## Result

Done on 2026-12-05 (status `review` until merged).

- `src/Csd.Core/Contracts`: `DiagramModel`, `CanvasSize`, `Box`, `BoxHeader`, `TypeKind`, `Compartment`, `CompartmentKind`, `MemberLine`, `Edge`, `EdgeKind`, `Anchor`, `EdgeLabel`, `LabelRole`, `TextAnchor`, `Qualifier`, `Note`, `HiddenElement`, `RenderResult`, `Diagnostic`, `DiagnosticSeverity`.
- Tests:
  - `Contracts/DiagramModelTests`: fixture round trip, box and edge shapes with and without optionals, model with title/canvas/hidden, RenderResult without model, all six enums.
  - `tests/Csd.Core.Tests/Fixtures.cs`: shared helper that finds the repository root and the fixtures.
  - `packages/contract/test/fixture.test.ts`; `resolveJsonModule` is on in `packages/contract/tsconfig.json`.
- `generated.ts` regenerated. `dotnet test`: 54 core and 18 architecture tests pass. `npm run typecheck`, `build` and `test` pass.
