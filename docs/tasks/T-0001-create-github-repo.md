---
id: T-0001
type: chore
phase: 01-planning
module: none
status: doing
priority: high
depends-on: []
---

# T-0001: Create the GitHub repository and push

## Description

Create a **private** GitHub repository `CSharpDiagram` and push `main`. Creating the repo and pushing are outward-facing: ask the user before doing either.

## Acceptance criteria

- [ ] User confirmed repository name, visibility and owner.
- [ ] Repository created (`gh repo create CSharpDiagram --private --source . --push`), `main` pushed.
- [ ] CI workflow ran; the .NET job passes (the TypeScript job needs T-0007).

## Notes

## Result

*Filled in when the task is done (spikes: findings, chosen option, links to ADR changes).*
