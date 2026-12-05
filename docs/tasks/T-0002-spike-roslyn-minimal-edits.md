---
id: T-0002
type: spike
phase: 01-planning
module: none
status: doing
priority: high
depends-on: []
---

# T-0002: Minimal attribute rewriting with Roslyn

## Description

Find the technique for Editing (phase 05): change one attribute in a `.csd` (add, replace arguments, remove; also inside a list like `[Position(1, 2), Color("x")]`) and produce **minimal** `TextEdit`s that keep formatting, comments and attribute order elsewhere. Compare: (a) Roslyn syntax rewriting + diff of the changed span, (b) direct span-based text edits computed from syntax node positions. Include `using Csd;` insertion and removing an attribute list that becomes empty.

## Acceptance criteria

- [ ] Prototype for both approaches on `examples/AbstractFactory/AbstractFactory.csd`.
- [ ] Result section: chosen approach, edge cases (trivia, empty lists, line endings), sample code.
- [ ] Phase 05 outline updated if the result changes it.

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*
