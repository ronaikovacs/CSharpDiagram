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

    /// <summary>
    /// From the start of the line after the previous token (blank lines, comments, doc) to the end of the declaration's
    /// last line; only the declaration itself (and the spaces after it) when it shares a line with other text.
    /// </summary>
    public static TextSpan RemovalSpan(SourceText source, MemberDeclarationSyntax declaration)
    {
        var own = OwnStart(declaration);
        var first = source.Lines.GetLineFromPosition(own.SpanStart);
        var last = source.Lines.GetLineFromPosition(declaration.Span.End);
        var alone = source.ToString(TextSpan.FromBounds(first.Start, own.SpanStart)).Trim().Length == 0
            && source.ToString(TextSpan.FromBounds(declaration.Span.End, last.End)).Trim().Length == 0;
        if (alone)
        {
            return TextSpan.FromBounds(own.FullSpan.Start, last.EndIncludingLineBreak);
        }

        var end = declaration.Span.End;
        while (end < last.End && source[end] is ' ' or '\t')
        {
            end++;
        }

        return TextSpan.FromBounds(own.SpanStart, end);
    }

    /// <summary>Whether <paramref name="position"/> is the first non-blank text on its line.</summary>
    public static bool StartsLine(SourceText source, int position) =>
        source.ToString(TextSpan.FromBounds(LineStart(source, position), position)).Trim().Length == 0;

    /// <summary>The token whose leading trivia holds the declaration's doc comment (before or after its attribute lists).</summary>
    public static SyntaxToken DocToken(MemberDeclarationSyntax declaration)
    {
        foreach (var token in declaration.AttributeLists.Select(l => l.GetFirstToken()).Append(AfterAttributes(declaration)))
        {
            if (token.LeadingTrivia.Any(IsDoc))
            {
                return token;
            }
        }

        return OwnStart(declaration);
    }

    private static bool IsDoc(SyntaxTrivia t) => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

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
        var docs = token.LeadingTrivia.Where(IsDoc).ToList();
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
            if (source.ToString(TextSpan.FromBounds(end, endLine.End)).Trim().Length == 0)
            {
                // A /** */ comment, or a /// comment without its line break, alone on its line: take the rest of the line.
                end = endLine.EndIncludingLineBreak;
            }
            else
            {
                // Code follows on the same line (/** Doc */ public class A): it moves to its own line.
                while (end < endLine.End && source[end] is ' ' or '\t')
                {
                    end++;
                }

                text += indent;
            }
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
