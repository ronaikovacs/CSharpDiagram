---
id: T-0041
type: chore
phase: 08-module-vscode
module: contracts
status: done
priority: high
depends-on: []
---

# T-0041: Sign-off of phases 03–07 and the parked decisions

## Description

The user signed off phases 03–07 on 2026-12-07 and answered the parked questions of the night report:

- **P-01:** the engine's output replaces the hand-written `AbstractFactory.model.json` (now the golden file).
- **P-02:** engine error codes move to -32010 (`unsupportedProtocol`), -32011 (`unreadableText`), -32012 (`invalidEdit`), clear of StreamJsonRpc's -32000..-32004.
- **P-03:** when an edit gives no text edits, the host re-sends the current model (diagram-contract 2.3 step 7). The host side is built in phase 08.

## Acceptance criteria

- [x] Phase docs 03–07 say done and signed off; the night report records the answers.
- [x] One golden `AbstractFactory.model.json`; tests and the canvas use it.
- [x] `ErrorCodes`, diagram-contract 9.2 and the generated TypeScript use the new codes; engine tests see the codes in a StreamJsonRpc client.
- [x] diagram-contract 2.3 has the no-op rule.
