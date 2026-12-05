---
id: T-0013
type: task
phase: 02-module-contracts
module: Contracts
status: review
priority: high
depends-on: [T-0011]
---

# T-0013: Canvas edit union

## Description

Add `CanvasEdit` (discriminator `kind`) with its 18 cases from diagram-contract 5.1, plus the enums `AnchorEnd` and `MemberEdgeKind`. Regenerate the TypeScript types.

## Acceptance criteria

- [x] One test per case: C# → JSON matches the spec's shape (discriminator first, absolute coordinates, `SetColorEdit` without `color` omits it) and JSON → C# round-trips.
- [x] `BatchEdit` with nested edits (including a nested batch) round-trips.
- [x] A `kind` that is not the first property is accepted; an unknown `kind` throws `JsonException`.
- [x] TypeScript: a test shows that `switch (edit.kind)` narrows to each case and is exhaustive (`never` check).
- [x] Generated file up to date; all builds and tests pass.

## Notes

- **Finding:** a union object without an exactly spelled `kind` throws `NotSupportedException`, not `JsonException`. This applies when `kind` is missing, misspelled as `"Kind"`, or missing on an edit nested in a `batch`. The cause is that System.Text.Json cannot create the abstract base type. The module contract's *Errors* paragraph now says this, so phase 06 maps both exceptions to `invalidEdit`.
- The 18 cases live in one file, `CanvasEdit.cs`. A union is one concept, and the base type has to list every case in its attributes anyway.
- **Coordinates** are `double`. The canvas sends plain numbers and the engine rounds them (5.1); the type's summary says so.
- **Review** by a separate reviewer agent, 2026-12-05: nothing blocking.
  - Fixed: the *Errors* paragraph now says "spelled exactly".
  - Fixed: added tests for a wrongly cased property name, a number sent as a string, a wrongly cased `kind`, and a nested edit without `kind`.
  - Fixed: the `rerouteEdge` doc now says `To` is written only when needed.
  - Fixed: the `moveLabel` x/y docs.
  - The reviewer accidentally wrote a stray file in `tools/Csd.ContractGen`, then deleted it. I checked that it is gone.

## Result

Done on 2026-12-05 (status `review` until merged).

- **C# types:**
  - `src/Csd.Core/Contracts/CanvasEdit.cs`: the union and its 18 cases.
  - `AnchorEnd.cs` and `MemberEdgeKind.cs`.
- **Tests:**
  - `Contracts/CanvasEditTests` checks the following:
    - Spec JSON for every case, with the discriminator written first.
    - A round trip for every case.
    - Every edit kind has a test case (reflection, 18 kinds).
    - Nested batches.
    - A discriminator that comes last.
    - `JsonException` for invalid edits, and `NotSupportedException` for a missing or miscased discriminator.
  - `packages/contract/test/canvas-edit.test.ts`: an exhaustive `switch` with a `never` check. Removing the `show` case fails `tsc`, which I checked.
- **Results:** `generated.ts` regenerated. `dotnet test`: 105 core and 18 architecture tests pass. `npm run typecheck`, `build` and `test` pass.
