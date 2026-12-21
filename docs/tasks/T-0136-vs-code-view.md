---
id: T-0136
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: high
depends-on: [T-0134]
---

# T-0136: Code view colouring and Error List

## Description

C# colouring for the code view with a classifier of our own (P-1, decided 2026-12-21; ADR 0008 amendment): keywords, strings, comments, numbers, attributes, in Visual Studio's colours. Engine diagnostics go to the Error List; a double-click goes to the line.

## Acceptance criteria

- [ ] Problems double-click to their line.
- [x] The code view is coloured in light and dark; the classifier has unit tests. (Light / dark seen by the user in T-0138.)
- [ ] Problems appear in the Error List while typing (after the render debounce) and disappear when fixed.

## Result

- `Code/CsdTokenizer`: a small lexer for colouring only (comments, regular / verbatim / raw / interpolated strings, characters, numbers, keywords, attribute names). 14 unit tests, including the AbstractFactory example.
- `Code/CsdClassifier`: the `csd` content type (base `code`, `.csd` extension) and a MEF classifier in Visual Studio's standard colours; attribute names use Roslyn's "class name" colour when C# is installed. The diagram pane switches a buffer made by our factory to `csd` (the check log shows `content type csd`).
- `Code/ErrorList`: engine diagnostics of each `model` message replace the document's entries in the Error List; Navigate opens the code view at the line.
- The Error List belongs to the diagram view: closing the diagram clears its entries, also when the code view stays open. Known limits of the colouring lexer: contextual keywords (`value`, `file`, `get` …) are coloured everywhere, and an interpolated string with quotes inside its holes ends early.
- Checked by `check-in-vs.ps1`: content type `csd`, first model shown. **Not seen here:** the colours themselves and Error List entries (the screen was locked; the example has no problems). Both go to the user's check, T-0138.
