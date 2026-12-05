---
id: T-0001
type: chore
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0001: Create the GitHub repository and push

## Description

Create a **private** GitHub repository `CSharpDiagram` and push `main`. Creating the repo and pushing are outward-facing: ask the user before doing either.

## Acceptance criteria

- [x] User confirmed repository name, visibility and owner.
- [x] Repository created (`gh repo create CSharpDiagram --private --source . --push`), `main` pushed.
- [x] CI workflow ran; the .NET job passes (the TypeScript job needs T-0007).

## Notes

## Result

Done on 2026-12-05:

- Private repository https://github.com/ronaikovacs/CSharpDiagram (account `ronaikovacs`), remote `origin`, `main` tracks `origin/main`.
- First CI run (commit `b6cf4f9`): both jobs green (.NET build and test, TypeScript build and test). It warned that `actions/checkout@v4`, `setup-node@v4` and `setup-dotnet@v4` target the deprecated Node.js 20.
- Fixed in commit "ci: update GitHub Actions to current majors, Node.js 26": `checkout@v7`, `setup-node@v7`, `setup-dotnet@v6`, CI on Node.js 26 (same LTS as the dev machine). Second run: both jobs green, no annotations.
- Not set up (not part of this task): branch protection for `main`, required checks. Worth adding once pull requests are used.
