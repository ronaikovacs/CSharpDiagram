---
id: T-0139
type: spike
phase: 19-visual-studio-editor
module: visualstudio
status: doing
priority: medium
depends-on: [T-0136]
---

# T-0139: Spike: code view colouring with Roslyn in Visual Studio

## Question

Can the Visual Studio code view be coloured by Roslyn's compiler API (ADR 0014, option 3), using Visual Studio's own Roslyn and in-memory stubs, fast enough and without shipping Roslyn?

## Success criteria

- [ ] The VSIX ships no `Microsoft.CodeAnalysis*` assembly, and the classifier loads and runs inside Visual Studio 18.13.
- [ ] `AbstractFactory.csd`: types, interfaces, enums, methods, constructors, properties, parameters, enum members (declared and used) and attribute names get C# colours. Checked by a unit test and by the user.
- [ ] One classification of the example takes under 100 ms after warm-up.

## Result

(spike in progress; code on `spike/T-0139-roslyn-colouring`, never merged)
