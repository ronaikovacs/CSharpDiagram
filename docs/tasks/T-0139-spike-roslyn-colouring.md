---
id: T-0139
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: review
priority: medium
depends-on: [T-0136]
---

# T-0139: Spike: code view colouring with Roslyn in Visual Studio

## Question

Can the Visual Studio code view be coloured by Roslyn's compiler API (ADR 0014, option 3), using Visual Studio's own Roslyn and in-memory stubs, fast enough and without shipping Roslyn?

## Success criteria

- [x] The VSIX ships no `Microsoft.CodeAnalysis*` assembly, and the classifier loads and runs inside Visual Studio 18.13.
- [x] `AbstractFactory.csd`: types, interfaces, enums, methods, constructors, properties, parameters, enum members (declared and used) and attribute names get C# colours. Checked by a unit test and by the user.
- [x] One classification of the example takes under 100 ms after warm-up.

## Result

**Yes.** The code is on `spike/T-0139-roslyn-colouring` (never merged).

- `RoslynColouring` parses the text and compiles it in memory with stubs generated for undeclared attributes (`Csd.<Name>Attribute`, generic arity and named arguments included), types (`Csd.Generated`, with arity), and enums used as `X.Y`. It then classifies tokens by syntax kind and symbol. The classifier maps the result to Visual Studio's C# classification types (`class name`, `interface name`, `enum member name`, `method name` …).
- The VSIX contains only `Csd.VisualStudio.dll`. A packaging test checks that no `Microsoft.CodeAnalysis*`, `System.Collections.Immutable` or `System.Reflection.Metadata` is shipped. Visual Studio 18.13 loads its own Roslyn 5.13 through its binding redirect, with no load errors.
- Unit tests: the example gives interfaces, classes, methods, attribute names, `DependencySource` (enum) and `ReturnType` (enum member). In-file declarations and uses give enum members, constructors, type parameters, properties, fields and parameters. A test run averages under 100 ms.
- In Visual Studio, from the log: the first colouring took **639 ms** (cold), and each later one 9–16 ms (319 spans).
- **The user checked it (2026-12-21): "Looks like C#".**

**Recommendation:** accept ADR 0014 and build it (T-0140). Do the first colouring off the UI thread, or warm Roslyn up when the package loads, so that opening the code view doesn't pause for about 0.6 s.
