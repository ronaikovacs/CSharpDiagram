---
id: T-0116
type: task
phase: 17-export-and-skeletons
module: conversion
status: review
priority: high
depends-on: []
---

# T-0116: Engine: `.csd` → C# skeleton

## Description

`csd/skeleton { uri, text }` → `{ files, diagnostics }` implements csd-syntax 6.3 in `Csd.Core.Conversion` (`SkeletonGenerator`, Roslyn): diagram attributes, `[diagram: …]` and `using Csd;` removed; methods, constructors and operators without a body get `throw new NotImplementedException();`; existing bodies, doc comments and delegates as written; positional records when 3.5 allows it; one file per top-level type at `<Namespace path>/<TypeName>.cs` (D-199, D-200).

## Acceptance criteria

- [x] `csd/skeleton` in Contracts, diagram-contract 6.2, the engine and the generated TypeScript.
- [x] The skeletons of both examples compile (a test compiles them with Roslyn against the runtime's reference assemblies).
- [x] Interface, abstract, extern and partial members get no body; a `.csd` with errors gives no files and its diagnostics (D-199).
- [x] Tests for paths (nested namespaces, generics, the `Order`/`Order<T>` clash), records and usings.

## Notes

- `SkeletonGenerator.Generate` (public, `Csd.Core.Conversion`) checks the model's errors; `SkeletonWriter` (internal) works on the Roslyn tree: diagram attributes out (whole lists removed keeping their leading trivia, so doc comments stay), positional records (3.5), throwing bodies, then `NormalizeWhitespace` (4 spaces, `\n`): existing bodies keep their code, not their layout.
- Compile check: the tests compile the files with Roslyn against the runtime's assemblies (`TRUSTED_PLATFORM_ASSEMBLIES`), nullable on.
- D-203 (night): a `.csd` has no constructor initializers, so a constructor whose base class (declared in the file) has no parameterless constructor gets `: base(…)` with the base's first constructor: matching parameters by name and type, else `default(T)!`. Without it the examples did not compile. Bases outside the file or generic ones get nothing.
- `using System;` is added when a file throws `NotImplementedException` and the text has no `using System;`.
- Partial parts of a type go into one file, one after the other.
- Review: four blockers, fixed: global usings (first file only, before the others), usings of namespace blocks (kept, after `namespace X;`), D-203 for classes without constructors and for records (positional bases too). Also fixed: private base constructors skipped, bases with optional-only constructors left alone, `ref`/`out`/`in` bases skipped, static/private/sealed interface members get bodies, partial methods with an access modifier, `Csd`-rooted usings and aliases removed, case-insensitive path clashes (`_2`), constructor docs and attributes keep a record expanded. Left: generic bases, bases outside the file and parameter types that only resolve in the base's namespace get no `: base(…)`; `#nullable` and file-level comments, `extern alias` and assembly attributes are not copied; set-only and explicit-interface properties stay as written; `NormalizeWhitespace` drops the `.csd`'s blank lines between members.
