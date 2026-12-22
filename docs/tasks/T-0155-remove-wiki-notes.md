---
id: T-0155
type: chore
phase: 21-polish
module: none
status: review
priority: low
depends-on: []
---

# T-0155: Remove the old wiki files

## Description

Delete the `wiki/` folder. Its files are only "this page moved" notes since T-0153, kept because the published 1.1.0 pages link to them.

Merge it as part of the next release: from then on the Marketplace pages link to the GitHub wiki. The README of an installed 1.1.0 keeps its old links until it is updated. T-0158 checks the Marketplace links after the release.

## Acceptance criteria

- [x] `wiki/` is gone and no current doc links to it (old reports and tasks may name it, without a link).
