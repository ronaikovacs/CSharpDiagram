# Phase 99 — Maintenance

## Goal

Keep the released extension healthy: fix bugs, update dependencies, ship releases, refactor and keep the docs current.

## Entry criteria

- Milestone M5 (v1 release candidate) reached.

## Recurring work

| Work | Cadence | Notes |
|---|---|---|
| Bug triage | On new bugs | `B-NNNN` files in [../tasks/](../tasks/README.md), priority and module set |
| Dependency updates | Monthly | NuGet (`Directory.Packages.props`), npm (`package-lock.json`), .NET SDK (`global.json`), VS Code engine version |
| Releases | When fixes or features are ready | Version bump (SemVer) in `packages/vscode/package.json`, changelog, `vsce package`, Marketplace publish (needs a publisher account; user does the publishing) |
| Refactoring | As needed | Behaviour unchanged; architecture tests must pass |
| Docs | With every change | Specs, contract, ADRs, task index |

Later features (Mermaid export, language server, attribute library, Visual Studio extension, skeleton generation, project loading) are planned as new module phases, not as maintenance.

## Agents and handoffs

| Step | Role | Input | Output |
|---|---|---|---|
| 1 | Triager | Bug report | `B-NNNN` file: reproduction, module, priority |
| 2 | Fixer | Bug file | Failing test first, then fix; status `review` |
| 3 | Verifier | Fix + bug file | Reproduction re-run, regression tests pass; status `done` |

**Final say:** the user. Stop and ask before releases, publishing, or any change to the file format or contract.

## Exit criteria

None; the phase runs for the lifetime of the product.
