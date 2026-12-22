---
id: T-0154
type: chore
phase: 21-polish
module: none
status: review
priority: medium
depends-on: []
---

# T-0154: Update dependencies

## Description

Bring the npm and NuGet packages up to date. State on 2026-12-22 for npm (`npm outdated`); NuGet is not checked yet:

| Package | Now | Latest |
|---|---|---|
| `@types/node` | 22.20.7 | 26.6.12 |
| `@types/vscode` | 1.146.0 | 1.150.0 |
| `@vscode/test-electron` | 3.1.0 | 4.0.0 |
| `typescript` | 5.9.3 | 7.1.2 |
| `vscode-jsonrpc` | 8.2.1 | 10.0.2 |

- New major versions one at a time, each with its release notes read. One that needs larger changes becomes its own task.
- `@types/node` stays on the Node.js version the project uses (22).
- `@types/vscode` must fit the oldest VS Code we support (`engines.vscode`, now `^1.100.0`); it is already newer than that. Decide: lower the types or raise the minimum.
- VsixPublisher stays pinned at 18.12.1606 unless a newer one is shown to publish (T-0149).
- The user decides whether to turn on GitHub's Dependabot alerts (off today).

## Acceptance criteria

- [x] npm and NuGet packages are current, or the reason why not is noted here.
- [x] `npm audit` and `dotnet list package --vulnerable --include-transitive` report nothing, or the finding is noted here.
- [x] Third-party notices match the shipped packages.
- [x] All suites green; both VSIX files build.

## Notes

Done on 2026-12-22 (night mode).

| Package | From | To |
|---|---|---|
| `vscode-jsonrpc` | 8.2.1 | 10.0.2 |
| `typescript` | 5.9.3 | 7.1.2 (it no longer finds `@types` by itself: `types` added to the canvas `tsconfig.json`) |
| `@types/node` | 22.20.7 | 22.20.8 |
| `@types/vscode` | 1.146.0 | 1.100.0 (D-223) |
| `StreamJsonRpc` | 2.26.150 | 2.26.154 |
| `Microsoft.Extensions.Logging.Console` | 10.0.15 | 10.0.16 |
| `Microsoft.NET.Test.Sdk` | 17.14.1 | 18.13.0 |
| `coverlet.collector` | 6.0.4 | 10.1.1 |
| `xunit.runner.visualstudio` | 3.1.4 | 4.0.2 |

- **D-223:** `@types/vscode` is held at `~1.100.0`, the oldest VS Code we support, so using a newer API fails the type check. The minimum stays.

Held back, with the reason:

- `@vscode/test-electron` 4: needs Node.js 24.5; the project supports 22 and up.
- `Microsoft.CodeAnalysis.CSharp` 5.13: the Visual Studio extension compiles against it and Visual Studio loads its own, so a newer one would shut out older Visual Studio 2026 updates (ADR 0014).
- `Microsoft.VisualStudio.SDK` 18 and `Microsoft.Web.WebView2`: 17.14 API and compile-only, by ADR 0011 and T-0129.
- `xunit` 2.9.3 is the last 2.x; version 3 is a separate package (`xunit.v3`) and a migration of its own.
- `System.Text.Json` and `Microsoft.Extensions.*` 11: they belong to .NET 11; we are on .NET 10.

Security:

- `npm audit` reports nothing: `glob` (used by mocha only) is overridden to 14.0.6 or newer.
- `dotnet list package --vulnerable` reports `MessagePack` 2.5.192 (high, GHSA-hv8m-jj95-wg3x) for `Csd.VisualStudio`. It comes with `Microsoft.VisualStudio.SDK`, is compile-only and is **not in the VSIX**; the engine ships 2.5.307, which is not affected.
