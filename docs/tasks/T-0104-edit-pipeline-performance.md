---
id: T-0104
type: bug
phase: 15-polish-and-speed
module: editing
status: todo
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

- [ ] Profile one edit on the N = 200 file and name the slow step(s).
- [ ] Fix them, or record why not; a test or benchmark guards the N = 200 case (target: under 1 s).
