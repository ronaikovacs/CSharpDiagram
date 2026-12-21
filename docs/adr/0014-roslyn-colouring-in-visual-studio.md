# ADR 0014: Code view colouring in Visual Studio with Roslyn

- **Status:** Accepted (spike T-0139, 2026-12-21)
- **Date:** 2026-12-21

## Context

The Visual Studio code view is coloured by a small lexer of our own (ADR 0008 amendment, P-1). In the user's check (T-0138) it lacked colours that C# has: methods, constructors, enum members. Patching the lexer each time never quite reaches C#. Roslyn does not colour a `.csd` by itself: it only handles `.cs` documents, and a `.csd` does not compile (diagram attributes, referenced types that are not declared).

## Options

1. **Keep the lexer** and extend it. Small, never exactly C#.
2. **Register `.csd` with Visual Studio's C# language service.** Uncertain, and IntelliSense and code fixes would attach to a diagram file.
3. **Our classifier on Roslyn's compiler API.** Parse the `.csd` with `Microsoft.CodeAnalysis.CSharp` and compile it in memory, together with:
   - the `Csd` attribute library (csd-syntax 4.1);
   - stubs for referenced types that are not declared in the file, generated in memory and never written into the file.
   Then classify each token from its syntax kind and its symbol (class, interface, enum, struct, type parameter, method, property, field, enum member, parameter, namespace), using Visual Studio's own C# classification types.
4. **Roslyn Workspaces' `Classifier`** on an ad-hoc workspace. Exact C# colours, but a much larger API surface (MEF host services, workspace assemblies) whose versions are tied to Visual Studio internals.

## Decision

Option 3. Spike T-0139 confirmed it: C# colours (checked by the user), no Roslyn shipped, 9–16 ms per colouring in Visual Studio after a cold first run of about 0.6 s.

- The host compiles against the repository's pinned `Microsoft.CodeAnalysis.CSharp` (5.12) as compile-only. The VSIX ships no Roslyn assembly: Visual Studio loads its own (5.13 in Visual Studio 18.13, with a binding redirect `0.0.0.0–5.13.0.0`).
- The file format does not change: the stubs and the attribute library exist only in memory.

## Consequences

- C# colours in the code view, including ones that need meaning: attribute names, referenced types, enum members where they are used.
- A new host dependency on Visual Studio's Roslyn. The pinned version must stay at or below the oldest supported Visual Studio's Roslyn. A packaging test checks that no Roslyn assembly is in the VSIX; a test pins the compile version.
- Classification costs a parse and an in-memory compilation per text version. The spike measures it.
- The lexer (`CsdTokenizer`) is removed once option 3 replaces it.
- The `Csd` attribute library (csd-syntax 4.1) gets a first in-memory form. A shipped library (source file or NuGet) stays a separate task.
- Amends ADR 0008's Visual Studio amendment (P-1).
