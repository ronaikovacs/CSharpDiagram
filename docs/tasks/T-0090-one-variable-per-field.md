---
id: T-0090
type: task
phase: 12-adding-members
module: editing
status: review
priority: high
depends-on: [T-0085]
---

# T-0090: One variable per field, public interface members

## Description

Your review of phase 11 (2026-12-10): a field declaring several variables (`private int _a, _b;`) is illegal, and so is a non-public interface member. Decisions D-122, D-131, D-134 and part of D-139 and D-161 are replaced by D-173 and D-174.

See [phase 12](../plan/12-adding-members.md).

## Acceptance criteria

- [x] csd-syntax 3.2 / 3.3 / 6.1, diagram-contract 5.2 and the Model diagnostic table updated first.
- [x] CSD0015 (error, once per declaration) for a field or field-like event declaring several variables; the variables are still read.
- [x] CSD0016 (error) for `private`, `protected` or `internal` on an interface member; the member is still read.
- [x] An edit on such a member, or on its edge, splits the declaration first (one per variable, attributes copied, indentation and newline kept); other declarations are left alone. Covers `setAccess`, `setMultiplicity`, `renameMember`, `editMember`, `deleteMember`, `hide` / `show` and the edge edits.
- [x] `setTypeKind` to interface is rejected while a member is not public (explicit implementations and static constructors aside); interface → class still writes `public`.
- [x] C# → `.csd` writes one declaration per variable and leaves out non-public interface members.
- [x] Build, all tests and architecture tests green.

## Notes

- `FieldSplitter` (Editing.Internal) runs before the handler; the handler then works on the split text. The split code inside `editMember` / `deleteMember` is gone.
- The doc comment stays with the first declaration of a split; attributes are copied to each; comments next to a variable follow it.
- Reviewer: note edits were not split (blocker, fixed); comments, indentation after other code, accessor access and the `protected internal` wording fixed. Known limits in D-175.
