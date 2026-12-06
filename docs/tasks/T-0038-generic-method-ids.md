---
id: T-0038
type: task
phase: 03-module-model
module: model
status: review
priority: medium
depends-on: []
---

# T-0038: Generic arity in method ids; explicit interface names in boxes

## Description

Decision review 2026-12-07 changed D-14: a generic method's id carries its arity like a generic type (`` Get`1(int) ``), so `Get(int)` and `Get<T>(int)` no longer share an id. An explicit interface implementation keeps `ILogger.Log` in its id but is shown as `Log` in boxes and role names.

## Acceptance criteria

- [x] diagram-contract 3.2 and csd-syntax 3.6 describe the new ids and display.
- [x] `Get(int)`, `Get<T>(int)`, `Get<T1,T2>(int)` get distinct ids (Model test).
- [x] `void ILogger.Log(string m)` is drawn `- Log(m : string)` in both member styles (Diagram test).
- [x] The "Show …" menu names hidden members the same short way; methods add type parameters and parameter types (`Cart.Get<T>(int)`).

## Notes

- Known, older and rare: an explicitly implemented interface operator (`IAdd<Money>.operator +`) and a plain `operator +` with the same parameters share an id. Left as is.
