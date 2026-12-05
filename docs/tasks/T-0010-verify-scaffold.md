---
id: T-0010
type: chore
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0010: Verify the scaffold on a clean clone

## Description

Clone the repository into a fresh directory and check that it restores, builds and passes all tests there, running the .NET steps of the CI workflow locally. Check that `.editorconfig`, `Directory.Build.props`, `.gitignore`, the PR template and the branch conventions exist and match [conventions.md](../conventions.md). Fix scaffold defects; record what cannot be verified here.

## Acceptance criteria

- [x] Clean clone: `dotnet restore`, `dotnet build -c Release`, `dotnet test -c Release` pass (the CI .NET job steps).
- [x] Architecture tests run and pass; a deliberate violation makes them fail.
- [x] Repository files match conventions.md (editorconfig rules, build props, gitignore, PR template, branch naming).
- [x] Not verifiable items listed below.

## Notes

## Result

Verified on 2026-12-05 in a fresh clone of commit `c54fef0` (scratch folder, deleted afterwards):

- `dotnet restore` / `dotnet build Csd.slnx -c Release`: 0 warnings, 0 errors. `dotnet test -c Release`: 2 + 17 tests passed.
- **Architecture rules bite:** a type in `Csd.Core.Model` using a `Csd.Core.Diagram` type made `ModuleDependsOnlyOnAllowedModules(Model)` fail, naming the violating type.
- **Code style bites:** a block-scoped namespace failed the build with `IDE0161` as an error (`EnforceCodeStyleInBuild` + warnings as errors).
- Files present and consistent with conventions.md: `.editorconfig`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `.gitignore`, `.gitattributes`, `.github/pull_request_template.md`, `.github/workflows/ci.yml`.
- **Fixed:** conventions.md named branch types only as Conventional Commit types, while the task index uses `spike/…`; conventions.md now allows `spike` and states that spike branches are never merged.

Not verifiable here:

- The GitHub Actions run itself (needs the repo, T-0001).
- The TypeScript CI job (needs Node.js and `package-lock.json`, T-0007).
