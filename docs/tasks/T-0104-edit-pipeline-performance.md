---
id: T-0104
type: bug
phase: 15-polish-and-speed
module: editing
status: review
priority: medium
depends-on: []
---

# T-0104: Edits are quadratic in the file size

## Description

Found while reviewing T-0099. A file with N classes like `C{i} : A { A X; A M(A a, A b); }` takes, for one edit:

| N | renameMember | renameType |
|---|---|---|
| 100 | 3.4 s | 5.0 s |
| 200 | 13.8 s | 21.7 s |
| 400 | 70 s | 104 s |

The time grows about 4–5× when N doubles, so some step of the edit pipeline (parse, diagram build, routing, `TextDiff`, `renamed` / `added`) is quadratic or worse. Real `.csd` files are much smaller, but a few hundred types should still edit quickly.

## Acceptance criteria

- [x] Profile one edit on the N = 200 file and name the slow step(s).
- [ ] Fix them, or record why not; a test or benchmark guards the N = 200 case (target: under 1 s). *Partly: see Notes; the rest is T-0109.*

## Notes

- **Slow steps** (profiled 2026-12-12): parsing is 0.15 s; nearly all the time is the edge router (`GridRouter`, about 7.7 s per diagram build for the file above). One edit built the diagram 4 times (handler context, `Renames` before and after, `Additions`), and the host's render afterwards a 5th time. The router runs one A* search per edge, twice (the second pass after spreading the ends), and each search visits nearly the whole grid because shared segments are penalised.
- **Fixed:**
  - D-190: `CsdParser.Parse` keeps the models of the last 8 texts, and `DiagramBuilder.Build` keeps the diagram per model and metrics (both immutable and deterministic; ADR 0004 allows caching inside the engine). An edit and the render after it now parse and build each text once.
  - The router's overlap cost was a pass over every earlier segment on the same line, per search step; it is now an integral lookup (two binary searches). The search no longer allocates per step.
  - Routes are unchanged on every golden file. The shared length is now a difference of running sums, so on a line with many segments it can differ from the old sum in the last bits; a tie between two equally good routes could then in theory go the other way.
- **Result** (one *move box* plus the render after it, generated diagrams with about 3 lines per type):

  | Types | Before | After |
  |---|---|---|
  | 40 | 0.59 s | 0.15 s |
  | 90 | 2.1 s | 0.5 s |
  | 190 | 13.9 s | 2.6 s |

  The file in the description (200 types, 400 lines into one box): the edit itself 13.8 s → 0.02 s, the render after it 3.4 s.
- **Not met:** under 1 s at 200 types. The user decides whether this partial result closes T-0104 (T-0108 depends on it). What is left is the router's search itself; making it faster changes the routes chosen (pass two only for the edges whose ends moved, a stronger A* bound, or per-edge reuse between renders). Parked as T-0109 for the user's decision. A tried bend-aware A* bound cut visited states by only 13% and was slower overall, so it was dropped.
- **Guard:** `CacheTests` (same text → same model, same model and metrics → same diagram, cancelled builds not cached, cached equals new). No timing test: CI machines vary too much for a reliable bound.
