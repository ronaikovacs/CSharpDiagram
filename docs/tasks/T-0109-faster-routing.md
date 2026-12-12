---
id: T-0109
type: task
phase: 99-maintenance
module: diagram
status: todo
priority: low
depends-on: [T-0104]
---

# T-0109: Faster automatic routing for big diagrams (parked, needs the user)

## Description

After T-0104, an edit plus the render after it takes 0.15 s at 40 types, 0.5 s at 90 and 2.6 s at 190. Almost all of it is the edge router: one A* search per line, run twice (the second time after the ends on a shared side are spread out), and each search visits most of the grid because overlapping earlier lines costs extra.

Every way to go much faster changes which route is chosen when several cost about the same, so automatic lines in existing diagrams can move a little. Options:

| # | Option | Gain (estimate) | Effect |
|---|---|---|---|
| 1 | Second pass only for lines whose ends moved when spreading; the others keep their first route | up to 2× | Routes differ slightly from today's |
| 2 | Reuse a line's route from the previous render when nothing near it changed (cache by the boxes and lines in its window) | large for small edits | Same routes as a fresh build only if the reuse test is exact; complex |
| 3 | Route in the background: the canvas shows the boxes and straight lines at once, routes follow | feels instant | Contract change (a second message) |

## Acceptance criteria

- [ ] The user picks an option (or none).
- [ ] An edit plus render at 190 types takes under 1 s, with goldens reviewed.
