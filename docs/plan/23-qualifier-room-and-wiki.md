# Phase 23 — Room for qualifiers, new wiki

> Code: `src/Csd.Core`, docs, GitHub wiki · Status: **done 2026-12-26 (M17)**; 1.3.1 published for both editors

## Goal

Qualifiers of one box never hide each other, and the wiki explains CSD from the idea to the details, with an image for each concept.

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0168](../tasks/T-0168-boxes-fit-qualifiers.md) | Boxes grow to fit their qualifiers | T-0167 |
| [T-0169](../tasks/T-0169-restructure-wiki.md) | Restructure the wiki, with images | T-0167 |
| [T-0170](../tasks/T-0170-phase-23-check-and-release.md) | Check and release phase 23 | T-0168, T-0169 |

Agents: as in phase 22 (implementer, a separate reviewer per PR, green CI before merge).

## Decisions

Answered by the user on 2026-12-26.

| # | Question | Decision |
|---|---|---|
| Q1 | A box with a written `Size` whose qualifiers do not fit | It is drawn larger; the `Size` in the file does not change |
| Q2 | Wiki pages next to the user's outline | *Shortcuts* and *Problems and FAQ*. The tutorial goes into *Basic concept*, Visual Studio into *How to install* and *File management* |
| Q3 | When the new wiki goes live | After the user has read the draft |

## Exit criteria

- All tasks done; the user has checked the boxes in an editor and the wiki draft.
