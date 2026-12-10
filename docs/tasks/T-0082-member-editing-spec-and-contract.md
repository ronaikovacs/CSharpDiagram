---
id: T-0082
type: task
phase: 12-adding-members
module: contracts
status: review
priority: high
depends-on: []
---

# T-0082: Spec and contract for member edits and model fields

## Description

Write the spec for the four new edits (`addMember`, `editMember`, `deleteMember`, `addBaseType`), the `MemberSpec` record, the model fields (`MemberLine.spec`, `Edge.spec`, `Box.memberKinds`, `DiagramModel.typeNames`) and `EditResult.added`. Add them to the C# contract and regenerate the TS types.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] diagram-contract 5.1/5.2 describe the edits, their rules and rejections; 4.x describes the new model fields.
- [x] C# records added; `npm run generate:contract` output committed; contract tests green.
- [x] Additive only: protocol version stays 0.1.

## Notes

- diagram-contract 4 (`typeNames`), 4.1 (`memberKinds`, `MemberLine.spec`, `MemberSpec`), 4.2 (`Edge.spec`), 5.1 (four edits), 5.2 (their rules), 6.2 (`EditResult.added`).
- C# records in `Contracts/MemberSpec.cs` and the edit records; TS regenerated. New model fields are optional (D-157).
- The host sends `added` as a `select` message (D-156), with a test. The engine rejects the new edit kinds as "not supported yet" until T-0084..T-0086; the golden coverage test skips them until then.
