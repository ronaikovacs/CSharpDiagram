---
id: T-0140
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: medium
depends-on: [T-0139]
---

# T-0140: Code view colouring with Roslyn

## Description

Build ADR 0014 from spike T-0139 (`spike/T-0139-roslyn-colouring`): `RoslynColouring` plus in-memory stubs, behind the existing `csd` classifier. Remove `CsdTokenizer` and its tests.

## Acceptance criteria

- [ ] The code view has C# colours for everything the spike covered, with unit tests ported from the spike.
- [ ] Opening the code view does not pause the UI: the first colouring runs off the UI thread (or Roslyn is warmed up when the package loads), and the classifier raises `ClassificationChanged` when it is ready.
- [ ] Packaging test: no Roslyn or Roslyn dependency in the VSIX. A test fails if the pinned `Microsoft.CodeAnalysis.CSharp` is newer than Visual Studio 18.13's Roslyn (5.13).
- [ ] Malformed text (half-typed code) never throws; at worst it is uncoloured.
