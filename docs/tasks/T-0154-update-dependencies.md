---
id: T-0154
type: chore
phase: 21-polish
module: none
status: todo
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

- [ ] npm and NuGet packages are current, or the reason why not is noted here.
- [ ] `npm audit` and `dotnet list package --vulnerable --include-transitive` report nothing, or the finding is noted here.
- [ ] Third-party notices match the shipped packages.
- [ ] All suites green; both VSIX files build.
