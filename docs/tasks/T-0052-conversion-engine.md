---
id: T-0052
type: task
phase: 09-module-conversion
module: conversion
status: review
priority: high
depends-on: [T-0051]
---

# T-0052: Service methods and engine requests

## Description

`CsdService.Create`, `AddTypes`, `Update`; engine methods `csd/create`, `csd/addTypes`, `csd/update`. See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [x] Engine tests call the three methods over JSON-RPC.
- [x] An unreadable `.csd` gives `UnreadableText`.

## Notes

- 2026-12-07: `CsdService.Create` / `AddTypes` / `Update` (unreadable → `UnreadableText`), engine methods in `EngineServer`. 4 engine tests (create = golden file; addTypes and update edits; unreadable for both).
