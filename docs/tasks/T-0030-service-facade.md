---
id: T-0030
type: task
phase: 06-module-engine-host
module: service
status: review
priority: high
depends-on: []
---

# T-0030: `CsdService` facade and `ServiceException`

## Description

Implement `Csd.Core.Service` per the phase 06 contract: `Initialize`, `Render`, `Edit`, `WarmUp`, `ServiceException`.

## Acceptance criteria

- [x] `Render` on the AbstractFactory fixture equals the Diagram pipeline output; unreadable text gives no model and the syntax diagnostics.
- [x] `Edit` returns the Editing edits and echoes the document version; edit errors become `ServiceException` with the 9.2 code.
- [x] `Initialize` rejects other protocol versions with -32001 (D-44).
- [x] Cancellation surfaces as `OperationCanceledException`.

## Notes

## Result
`CsdService` (Initialize, Render, Edit, WarmUp) and `ServiceException` in `Csd.Core.Service`; tests in `tests/Csd.Core.Tests/Service`.
