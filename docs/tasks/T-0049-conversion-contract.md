---
id: T-0049
type: task
phase: 09-module-conversion
module: conversion
status: review
priority: high
depends-on: []
---

# T-0049: Contract records, diagram-contract 6.2, generated TypeScript

## Description

Add the records of the phase doc contract to `Csd.Core.Contracts`, the three requests to diagram-contract 6.2, and regenerate `@csd/contract`. See the contract in [09-module-conversion.md](../plan/09-module-conversion.md).

## Acceptance criteria

- [x] Records `SourceFile`, `CreateParams`, `CreateResult`, `ConvertParams`, `ConvertResult` exist with XML docs.
- [x] diagram-contract 6.2 lists `csd/create`, `csd/addTypes`, `csd/update`.
- [x] `npm run generate:contract` output is committed; the generated-file test passes.

## Notes

- 2026-12-07: five records in `Csd.Core.Contracts`, `@csd/contract` regenerated, `SpecCoverageTests` and `02-module-contracts.md` list them. diagram-contract 6.2 has the three methods; 9.2 and `ErrorCodes.UnreadableText` mention them; 6.3 reserves CSD0200-0299 for Conversion.
