using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// A field declaring several variables is an error (csd-syntax 3.2): an edit on one of its members, or on that member's
/// edge, first splits the declaration into one declaration per variable, each with a copy of the attributes (D-173).
/// </summary>
internal static class FieldSplitter
{
    /// <summary>The text with the declarations the edit touches split, or null when it touches none.</summary>
    public static string? Split(CanvasEdit edit, EditContext c)
    {
        var declarations = Targets(edit, c)
            .Select(id => Member(c, id)?.Syntax)
            .OfType<VariableDeclaratorSyntax>()
            .Select(v => v.Parent)
            .OfType<VariableDeclarationSyntax>()
            .Where(v => v.Variables.Count > 1)
            .Select(v => v.Parent)
            .OfType<BaseFieldDeclarationSyntax>()
            .Distinct()
            .ToList();
        if (declarations.Count == 0)
        {
            return null;
        }

        var source = c.Model.Tree.GetText();
        return source.WithChanges(declarations.Select(d => Split(d, source, c.Newline))).ToString();
    }

    /// <summary>Ids the edit names that may be members (or member edges).</summary>
    private static IEnumerable<string> Targets(CanvasEdit edit, EditContext c)
    {
        var id = edit switch
        {
            RenameMemberEdit e => e.Member,
            SetMultiplicityEdit e => e.Member,
            SetQualifierEdit e => e.Member,
            EditMemberEdit e => e.Member,
            DeleteMemberEdit e => e.Member,
            SetAccessEdit e => e.Element,
            HideEdit e => e.Element,
            ShowEdit e => e.Element,
            RerouteEdgeEdit e => e.Edge,
            ResetRouteEdit e => e.Edge,
            SetAnchorEdit e => e.Edge,
            ResetAnchorEdit e => e.Edge,
            MoveLabelEdit e => e.Edge,
            SetEdgeKindEdit e => e.Edge,
            AddNoteEdit e => e.Owner,
            MoveNoteEdit e => NoteOwner(c, e.Note),
            SetNoteTextEdit e => NoteOwner(c, e.Note),
            DeleteNoteEdit e => NoteOwner(c, e.Note),
            _ => null,
        };
        if (id is null)
        {
            yield break;
        }

        yield return id;
        if (c.Diagram.Model.Edges.FirstOrDefault(e => e.Id == id)?.Member is { } member)
        {
            yield return member;
        }
    }

    private static string? NoteOwner(EditContext c, string note) => c.Diagram.Model.Notes.FirstOrDefault(n => n.Id == note)?.Owner;

    private static MemberDecl? Member(EditContext c, string id)
    {
        var split = id.IndexOf("::", StringComparison.Ordinal);
        return split < 0 ? null : c.Model.FindType(id[..split])?.Members.FirstOrDefault(m => m.Id == id);
    }

    /// <summary>
    /// <c>[A] public int x = 1, y;</c> → <c>[A] public int x = 1;</c> and <c>[A] public int y;</c> on the next line, at the same
    /// indentation. The doc comment and the comments before the declaration stay with the first one; a comment next to a
    /// variable goes to the end of its declaration.
    /// </summary>
    private static TextChange Split(BaseFieldDeclarationSyntax declaration, SourceText source, string newline)
    {
        var variables = declaration.Declaration.Variables;
        var head = source.ToString(TextSpan.FromBounds(declaration.SpanStart, variables[0].SpanStart));
        var line = source.Lines.GetLineFromPosition(declaration.SpanStart);
        var before = source.ToString(TextSpan.FromBounds(line.Start, declaration.SpanStart));
        var lineText = source.ToString(line.Span);
        var indent = before.Trim().Length == 0 ? before : lineText[..(lineText.Length - lineText.TrimStart().Length)];
        var pieces = variables.Select((v, i) => head + v + ";" + Comments(v.GetLeadingTrivia().Concat(v.GetTrailingTrivia())
            .Concat(i < variables.SeparatorCount ? variables.GetSeparator(i).TrailingTrivia : default)));
        return new TextChange(declaration.Span, string.Join(newline + indent, pieces));
    }

    private static string Comments(IEnumerable<SyntaxTrivia> trivia) => string.Concat(trivia
        .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia))
        .Select(t => " " + t));
}
