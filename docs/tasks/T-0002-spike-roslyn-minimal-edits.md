---
id: T-0002
type: spike
phase: 01-planning
module: none
status: done
priority: high
depends-on: []
---

# T-0002: Minimal attribute rewriting with Roslyn

## Description

Find the technique for Editing (phase 05): change one attribute in a `.csd` (add, replace arguments, remove; also inside a list like `[Position(1, 2), Color("x")]`) and produce **minimal** `TextEdit`s that keep formatting, comments and attribute order elsewhere. Compare: (a) Roslyn syntax rewriting + diff of the changed span, (b) direct span-based text edits computed from syntax node positions. Include `using Csd;` insertion and removing an attribute list that becomes empty.

## Acceptance criteria

- [x] Prototype for both approaches on `examples/AbstractFactory/AbstractFactory.csd`.
- [x] Result section: chosen approach, edge cases (trivia, empty lists, line endings), sample code.
- [x] Phase 05 outline updated if the result changes it.

## Notes

## Result

Done on 2026-12-05. Code on branch `spike/T-0002-roslyn-minimal-edits` (`spikes/T-0002`, never merged): `SpanEdits.cs` is approach (b), `TreeEdits.cs` is approach (a), and `Program.cs` is the check harness. Roslyn is `Microsoft.CodeAnalysis.CSharp` 5.12.0, parsed with `LanguageVersion.Latest`.

**Chosen approach: (b) span-based edits.** The parsed tree is only read. Each edit is a single `TextChange` computed from node and token spans. All 18 checks pass: every result parses without errors, and every edit is exactly one minimal change.

| Operation | (b) edit |
|---|---|
| Replace arguments | Replace the span of `ArgumentList`. If the attribute has no arguments yet, insert after the name. |
| Add to an existing list | Insert `, Name(args)` before the `]` of the first untargeted list that already holds a diagram attribute. Non-diagram lists (`[Serializable]`) are left alone. |
| Add a new list | Insert a new line `indent + [Name(args)] + newline` before the first token after all attribute lists, that is, after the doc comment and any existing lists. The indentation is taken from that line. If the token is not first on its line, insert `[Name(args)] ` inline. |
| Remove from a list | Remove `attr, ` (first) or `, attr` (others), together with the separator. |
| Remove the last attribute of a list | If the list is alone on its line, remove the whole line, including a trailing `//` comment. Otherwise remove the list plus the whitespace up to the next token. |
| File level | Insert `, X(...)` before the `]` of the first `[diagram: ...]` list. |
| `using Csd;` | Do nothing if it is present. Otherwise insert it before the first `using`, or at the top followed by a blank line. |

**Edge cases checked:**

- **Comments and trivia:** doc comments on types and on indented fields are kept above the new list. Trailing comments elsewhere are untouched.
- **Line endings:** the newline style is taken from the file's first end-of-line, so CRLF files keep CRLF.
- **Multi-line lists:** removing the second attribute works.
- **Lists on the declaration's line:** a list on the same line as the declaration is removed inline.
- **Names:** qualified names (`Csd.Position`) and the `Attribute` suffix (`ColorAttribute`) are matched.
- **Params paths:** `Draw` with a `params int[]` path is replaced as one argument list.

**Why not (a), syntax rewriting + `SyntaxTree.GetChanges`:**

- Replacing arguments works and gives one minimal change, the same as (b).
- **Naive inserts misplace trivia.** `AddAttributeLists` put the new list *above* the doc comment and ate the blank line before it, which detaches the doc comment from the type.
- **Manual trivia handling works but is fragile.** It gives correct output only when the declaration's leading trivia is moved onto the new list by hand, which is more code than (b) for the same result.
- **`RemoveNode` takes the trailing comment too.** With both `KeepNoTrivia` and `KeepLeadingTrivia`, the trailing comment on the list's line was also deleted, and further trivia work would be needed.
- (a) has no advantage for single-attribute edits. It could matter only for larger structural changes, which v1 does not have (Create .csd generates whole files).

**Consequences for Editing (phase 05):**

- `AttributeWriter` (in `Editing.Internal`) produces `TextEdit`s from spans of a freshly parsed tree of the current text. Editing is stateless, so it parses `text` itself.
- Batches: each sub-edit is computed against the original text. Overlapping edits on the same attribute list are merged before they are returned (diagram-contract: non-overlapping `TextEdit[]`).
- Recognising diagram attributes needs the list of Csd attribute names. That list should come from one place in Model or Contracts, not a hard-coded set like the one in the spike.
- No ADR change: this is an implementation technique inside Editing.Internal.

Sample (b), adding to an existing list:

```csharp
var target = decl.AttributeLists.FirstOrDefault(l => l.Target is null && l.Attributes.Any(IsDiagram));
if (target is not null)
    return new TextChange(new TextSpan(target.CloseBracketToken.SpanStart, 0), $", {name}{argText}");
```
