using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Conversion.Internal;

/// <summary>Text positions of declarations in a <c>.csd</c>: where the attribute lists end, doc comments, lines.</summary>
internal static class Syntax
{
    public static CSharpParseOptions Options { get; } = new(LanguageVersion.Preview, DocumentationMode.Parse);

    /// <summary>The first token after the declaration's attribute lists (a modifier or the keyword).</summary>
    public static SyntaxToken AfterAttributes(MemberDeclarationSyntax declaration) =>
        declaration.AttributeLists.Count > 0 ? declaration.AttributeLists[^1].GetLastToken().GetNextToken() : declaration.GetFirstToken();

    /// <summary>The first token of the declaration's own text: its first attribute list that is not <c>[diagram: …]</c>, else <see cref="AfterAttributes"/>.</summary>
    public static SyntaxToken OwnStart(MemberDeclarationSyntax declaration) =>
        declaration.AttributeLists.FirstOrDefault(l => l.Target?.Identifier.ValueText != "diagram") is { } list ? list.GetFirstToken() : AfterAttributes(declaration);

    /// <summary>From the start of the line after the previous token (blank lines, comments, doc) to the end of the declaration's last line.</summary>
    public static TextSpan RemovalSpan(SourceText source, MemberDeclarationSyntax declaration)
    {
        var start = OwnStart(declaration).FullSpan.Start;
        var last = source.Lines.GetLineFromPosition(declaration.Span.End);
        return TextSpan.FromBounds(start, last.EndIncludingLineBreak);
    }

    /// <summary>The whitespace at the start of the line that holds <paramref name="position"/>.</summary>
    public static string Indent(SourceText source, int position)
    {
        var line = source.Lines.GetLineFromPosition(position);
        var text = source.ToString(line.Span);
        return text[..(text.Length - text.TrimStart().Length)];
    }

    public static int LineStart(SourceText source, int position) => source.Lines.GetLineFromPosition(position).Start;

    /// <summary>Replaces the doc comment before <paramref name="token"/> with <paramref name="doc"/> (removes it when empty).</summary>
    public static void ReplaceDoc(Splice splice, SourceText source, SyntaxToken token, IReadOnlyList<string> doc, string indent)
    {
        var docs = token.LeadingTrivia.Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)).ToList();
        var text = string.Concat(doc.Select(l => $"{indent}{l}\n"));
        if (docs.Count == 0)
        {
            if (text.Length > 0)
            {
                splice.Insert(LineStart(source, token.SpanStart), text);
            }

            return;
        }

        var start = LineStart(source, docs[0].SpanStart);
        var end = docs[^1].Span.End;
        var endLine = source.Lines.GetLineFromPosition(end);
        if (end > endLine.Start)
        {
            // A /** */ comment, or a /// comment without its line break: take the rest of the line.
            end = endLine.EndIncludingLineBreak;
        }

        if (source.ToString(TextSpan.FromBounds(start, end)).ReplaceLineEndings("\n") != text)
        {
            splice.Replace(start, end, text);
        }
    }

    /// <summary><paramref name="text"/> with its continuation lines moved from <paramref name="from"/> to <paramref name="to"/> indentation.</summary>
    public static string Reindent(string text, string from, string to) =>
        string.Join("\n", text.ReplaceLineEndings("\n").Split('\n').Select((l, i) => i == 0 ? l : to + (l.StartsWith(from, StringComparison.Ordinal) ? l[from.Length..] : l.TrimStart())));
}
