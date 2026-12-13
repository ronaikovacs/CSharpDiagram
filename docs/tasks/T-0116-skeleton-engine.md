---
id: T-0116
type: task
phase: 17-export-and-skeletons
module: conversion
status: todo
priority: high
depends-on: []
---

# T-0116: Engine: `.csd` → C# skeleton

## Description

`csd/skeleton { uri, text }` → `{ files, diagnostics }` implements csd-syntax 6.3 in `Csd.Core.Conversion` (`SkeletonGenerator`, Roslyn): diagram attributes, `[diagram: …]` and `using Csd;` removed; methods, constructors and operators without a body get `throw new NotImplementedException();`; existing bodies, doc comments and delegates as written; positional records when 3.5 allows it; one file per top-level type at `<Namespace path>/<TypeName>.cs` (D-199, D-200).

## Acceptance criteria

- [ ] `csd/skeleton` in Contracts, diagram-contract 6.2, the engine and the generated TypeScript.
- [ ] The skeletons of both examples compile (a test compiles them with Roslyn against the runtime's reference assemblies).
- [ ] Interface, abstract, extern and partial members get no body; a `.csd` with errors gives no files and its diagnostics (D-199).
- [ ] Tests for paths (nested namespaces, generics, the `Order`/`Order<T>` clash), records and usings.
