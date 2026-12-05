using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace T0002;

/// <summary>Approach (b): edits computed directly from syntax node spans. The tree is only read.</summary>
static class SpanEdits
{
    public static string Newline(SyntaxNode root) =>
        root.DescendantTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.EndOfLineTrivia)).ToString() is { Length: > 0 } nl ? nl : "\n";

    static bool IsName(AttributeSyntax a, string name)
    {
        var n = a.Name switch
        {
            QualifiedNameSyntax q => q.Right.Identifier.Text,
            GenericNameSyntax g => g.Identifier.Text,
            IdentifierNameSyntax i => i.Identifier.Text,
            _ => a.Name.ToString(),
        };
        return n == name || n == name + "Attribute";
    }

    static IEnumerable<AttributeListSyntax> Lists(SyntaxNode decl) => decl switch
    {
        MemberDeclarationSyntax m => m.AttributeLists,
        _ => [],
    };

    /// <summary>Sets an attribute: replaces its arguments if present, otherwise adds it.</summary>
    public static TextChange Set(SyntaxNode root, MemberDeclarationSyntax decl, string name, string? args)
    {
        var existing = Lists(decl).SelectMany(l => l.Attributes).FirstOrDefault(a => IsName(a, name));
        var argText = args is null ? "" : $"({args})";
        if (existing is not null)
        {
            // Replace only the argument list (or insert one after the name).
            return existing.ArgumentList is { } al
                ? new TextChange(al.Span, argText)
                : new TextChange(new TextSpan(existing.Name.Span.End, 0), argText);
        }

        // Add to an existing list that already holds diagram attributes ...
        var target = Lists(decl).FirstOrDefault(l => l.Target is null && l.Attributes.Any(IsDiagram));
        if (target is not null)
        {
            return new TextChange(new TextSpan(target.CloseBracketToken.SpanStart, 0), $", {name}{argText}");
        }

        // ... otherwise insert a new line before the declaration's first non-attribute token,
        // i.e. after the doc comment and after existing (non-diagram) attribute lists.
        var firstToken = decl.GetFirstToken();
        var afterLists = Lists(decl).Any() ? Lists(decl).Last().GetLastToken().GetNextToken() : firstToken;
        return InsertLineBefore(root, afterLists, $"[{name}{argText}]");
    }

    /// <summary>Removes an attribute; removes the whole list (and its line, incl. a trailing comment) if it was the only one.</summary>
    public static TextChange Remove(SyntaxNode root, MemberDeclarationSyntax decl, string name)
    {
        var list = Lists(decl).First(l => l.Attributes.Any(a => IsName(a, name)));
        var attr = list.Attributes.First(a => IsName(a, name));
        if (list.Attributes.Count > 1)
        {
            var i = list.Attributes.IndexOf(attr);
            // Remove "attr, " (first) or ", attr" (others): the separator and the whitespace around it.
            var span = i == 0
                ? TextSpan.FromBounds(attr.SpanStart, list.Attributes[1].SpanStart)
                : TextSpan.FromBounds(list.Attributes.GetSeparator(i - 1).SpanStart, attr.Span.End);
            return new TextChange(span, "");
        }

        return RemoveListLine(root, list);
    }

    public static TextChange RemoveListLine(SyntaxNode root, AttributeListSyntax list)
    {
        var text = root.GetText();
        var line = text.Lines.GetLineFromPosition(list.SpanStart);
        var endLine = text.Lines.GetLineFromPosition(list.Span.End);
        var before = text.ToString(TextSpan.FromBounds(line.Start, list.SpanStart));
        var after = text.ToString(TextSpan.FromBounds(list.Span.End, endLine.End)).Trim();
        var aloneOnLine = string.IsNullOrWhiteSpace(before) && (after.Length == 0 || after.StartsWith("//", StringComparison.Ordinal));
        return aloneOnLine
            ? new TextChange(TextSpan.FromBounds(line.Start, endLine.EndIncludingLineBreak), "")
            : new TextChange(TextSpan.FromBounds(list.SpanStart, list.GetLastToken().GetNextToken().SpanStart), "");
    }

    /// <summary>Adds an attribute to the first [diagram: …] list.</summary>
    public static TextChange AddFileLevel(SyntaxNode root, string attrText)
    {
        var list = root.DescendantNodes().OfType<AttributeListSyntax>().First(l => l.Target?.Identifier.Text == "diagram");
        return new TextChange(new TextSpan(list.CloseBracketToken.SpanStart, 0), $", {attrText}");
    }

    /// <summary>Inserts "using Csd;" after the last using directive (or at the top).</summary>
    public static TextChange? EnsureUsingCsd(CompilationUnitSyntax root)
    {
        if (root.Usings.Any(u => u.Name?.ToString() == "Csd" && u.Alias is null))
        {
            return null;
        }

        var nl = Newline(root);
        if (root.Usings.Count > 0)
        {
            // Before the first using, to keep "using Csd;" on top as the spec examples do.
            return InsertLineBefore(root, root.Usings[0].GetFirstToken(), "using Csd;");
        }

        return new TextChange(new TextSpan(root.GetFirstToken().SpanStart, 0), $"using Csd;{nl}{nl}");
    }

    static TextChange InsertLineBefore(SyntaxNode root, SyntaxToken token, string content)
    {
        var text = root.GetText();
        var line = text.Lines.GetLineFromPosition(token.SpanStart);
        var indent = text.ToString(TextSpan.FromBounds(line.Start, token.SpanStart));
        if (!string.IsNullOrWhiteSpace(indent))
        {
            // Token is not first on its line (e.g. "[A] public class X"): insert inline.
            return new TextChange(new TextSpan(token.SpanStart, 0), content + " ");
        }

        return new TextChange(new TextSpan(line.Start, 0), indent + content + Newline(root));
    }

    static readonly HashSet<string> DiagramNames =
    [
        "Position", "Size", "Collapsed", "Color", "Note", "Hide", "Show", "ShowDependencies", "HideDependencies",
        "Association", "Aggregation", "Composition", "NoEdge", "Label", "Draw", "From", "To",
    ];

    static bool IsDiagram(AttributeSyntax a) => DiagramNames.Any(n => IsName(a, n));
}
