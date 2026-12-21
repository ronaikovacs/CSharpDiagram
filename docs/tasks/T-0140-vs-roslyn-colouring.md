---
id: T-0140
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: done
priority: medium
depends-on: [T-0139]
---

# T-0140: Code view colouring with Roslyn

## Description

Build ADR 0014 from spike T-0139 (`spike/T-0139-roslyn-colouring`): `RoslynColouring` plus in-memory stubs, behind the existing `csd` classifier. Remove `CsdTokenizer` and its tests.

## Acceptance criteria

- [x] The code view has C# colours for everything the spike covered, with unit tests ported from the spike.
- [x] Opening the code view does not pause the UI: the first colouring runs off the UI thread (or Roslyn is warmed up when the package loads), and the classifier raises `ClassificationChanged` when it is ready.
- [x] Packaging test: no Roslyn or Roslyn dependency in the VSIX. A test fails if the pinned `Microsoft.CodeAnalysis.CSharp` is newer than Visual Studio 18.13's Roslyn (5.13).
- [x] Malformed text (half-typed code) never throws; at worst it is uncoloured.

## Result

- `Code/RoslynColouring` (from the spike) behind `CsdClassifier`. `CsdTokenizer` and its tests are removed.
- No pause: the package warms Roslyn up on a background thread when it loads. Until that is done, a colouring request starts the work in the background, returns nothing, and raises `ClassificationChanged` when it is ready. After that, colouring runs when asked (10–20 ms).
- `Classify` never throws. Tests feed it half-typed text and every 97th prefix of the example.
- Tests: the packaging test checks that no Roslyn, `System.Collections.Immutable` or `System.Reflection.Metadata` is in the VSIX. A version test fails if the pinned `Microsoft.CodeAnalysis.CSharp` is newer than 5.13. 87 tests pass.- Review fixes: names written with `@`, one stub per name and arity, `$@"` strings, `foreach` / `catch` / pattern variables, older snapshots never replace newer colours. Above 50,000 characters colouring always runs in the background, with the last colours moved along with the edits.
- **D-214:** the VSIX accepts Visual Studio 18.0 and later, but the colouring is compiled against Roslyn 5.12. A Visual Studio whose Roslyn is older cannot load it. Then the code view just stays uncoloured (`Classify` catches the load error); the diagram is not affected.- Signed off by the user (2026-12-21): "Colours look right".
