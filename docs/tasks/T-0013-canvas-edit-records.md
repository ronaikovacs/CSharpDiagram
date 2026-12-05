---
id: T-0013
type: task
phase: 02-module-contracts
module: Contracts
status: doing
priority: high
depends-on: [T-0011]
---

# T-0013: Canvas edit union

## Description

Add `CanvasEdit` (discriminator `kind`) with its 18 cases from diagram-contract 5.1, plus the enums `AnchorEnd` and `MemberEdgeKind`. Regenerate the TypeScript types.

## Acceptance criteria

- [ ] One test per case: C# → JSON matches the spec's shape (discriminator first, absolute coordinates, `SetColorEdit` without `color` omits it) and JSON → C# round-trips.
- [ ] `BatchEdit` with nested edits (including a nested batch) round-trips.
- [ ] A `kind` that is not the first property is accepted; an unknown `kind` throws `JsonException`.
- [ ] TypeScript: a test shows that `switch (edit.kind)` narrows to each case and is exhaustive (`never` check).
- [ ] Generated file up to date; all builds and tests pass.

## Notes

## Result
