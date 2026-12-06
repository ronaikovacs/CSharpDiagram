---
id: T-0018
type: task
phase: 03-module-model
module: Model
status: done
priority: high
depends-on: [T-0017]
---

# T-0018: Remaining Model diagnostics and golden tests on the spec examples

## Description

Add the remaining Model diagnostics (CSD0003, CSD0007–CSD0013 in the contract table) and the phase's golden tests: `examples/AbstractFactory/AbstractFactory.csd`, `tests/fixtures/AbstractFactory.csd` and every C# code block of csd-syntax.md parse into the expected model with only the expected diagnostics. Check the phase acceptance criteria and update the specs where the implementation clarified them.

## Acceptance criteria

- [x] One test per diagnostic code CSD0001–CSD0013 (positive and negative case).
- [x] The AbstractFactory example: 12 types with the fixture's ids, members with the fixture's member ids, the expected attributes, no diagnostics.
- [x] Every code block in csd-syntax.md is extracted by a test and parses without syntax errors; their expected diagnostics are listed in the test.
- [x] Element ids of the fixture's boxes and member lines equal the ids the parser produces.
- [x] Phase doc *Contract* matches the code.

## Notes

## Result

- CSD0003 / CSD0010 per element (all partial parts together; target forms are left to Diagram, D-06); CSD0007 (`Colors`: hex or the 148 CSS names), CSD0008 (clamped), CSD0009, CSD0011, CSD0012 (info), CSD0013 in `AttributeReader`.
- Invalid colours and paths become `Invalid`; clamped anchors and parameter sources are corrected in the record.
- Golden tests (`GoldenTests`): the example equals the fixture; 12 types; box and member-line ids, ranges and docs equal `AbstractFactory.model.json`; all 10 csd-syntax code blocks parse without diagnostics (`{ ... }` placeholders replaced).
- `ModelDiagnosticTests`: one positive and one negative case per code CSD0001–CSD0013.
- Review fixes: contract text for `Invalid` and `Version`; golden tests also check positions, sizes and member edges.
