---
id: T-0018
type: task
phase: 03-module-model
module: Model
status: todo
priority: high
depends-on: [T-0017]
---

# T-0018: Remaining Model diagnostics and golden tests on the spec examples

## Description

Add the remaining Model diagnostics (CSD0003, CSD0007–CSD0013 in the contract table) and the phase's golden tests: `examples/AbstractFactory/AbstractFactory.csd`, `tests/fixtures/AbstractFactory.csd` and every C# code block of csd-syntax.md parse into the expected model with only the expected diagnostics. Check the phase acceptance criteria and update the specs where the implementation clarified them.

## Acceptance criteria

- [ ] One test per diagnostic code CSD0001–CSD0013 (positive and negative case).
- [ ] The AbstractFactory example: 12 types with the fixture's ids, members with the fixture's member ids, the expected attributes, no diagnostics.
- [ ] Every code block in csd-syntax.md is extracted by a test and parses without syntax errors; their expected diagnostics are listed in the test.
- [ ] Element ids of the fixture's boxes and member lines equal the ids the parser produces.
- [ ] Phase doc *Contract* matches the code.

## Notes

## Result
