---
id: T-0032
type: task
phase: 06-module-engine-host
module: service
status: todo
priority: high
depends-on: [T-0031]
---

# T-0032: Integration tests: process, initialize/render/edit, errors, cancellation

## Description

A test project starts `Csd.Engine` as a process and talks JSON-RPC to it over stdio.

## Acceptance criteria

- [ ] `initialize`, `diagram/render` (AbstractFactory, equal to the golden engine model) and `diagram/edit` (a golden edit) succeed.
- [ ] Protocol mismatch, unreadable text, invalid edit and cancellation give -32001, -32002, -32003 and -32800.
- [ ] `shutdown` + `exit` end the process with exit code 0.

## Notes

## Result
