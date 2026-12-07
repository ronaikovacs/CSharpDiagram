using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Conversion.Internal;

/// <summary>
/// Adds types, usings and <c>Include</c> patterns to a <c>.csd</c> text (D-72, D-74): new types go to the end of their
/// namespace; a file-scoped namespace becomes a block namespace when a type of another namespace is added.
/// </summary>
internal static class Placement
{
    private const string Indent = "    ";

    public static string AddTypes(string text, IReadOnlyList<CodeType> types)
    {
        if (types.Count == 0)
        {
            return text;
        }

        var root = Parse(text);
        if (root.Members.OfType<FileScopedNamespaceDeclarationSyntax>().FirstOrDefault() is { } fileScoped
            && types.Any(t => t.Namespace != Names.Clean(fileScoped.Name)))
        {
            text = ToBlock(text, fileScoped);
            root = Parse(text);
        }

        var source = SourceText.From(text);
        var blocks = new Dictionary<string, NamespaceDeclarationSyntax>(StringComparer.Ordinal);
        Collect(root.Members, "", blocks);
        var scoped = root.Members.OfType<FileScopedNamespaceDeclarationSyntax>().FirstOrDefault();
        var splice = new Splice();
        var end = new StringBuilder();
        foreach (var group in types.GroupBy(t => t.Namespace))
        {
            if (scoped is not null && Names.Clean(scoped.Name) == group.Key)
            {
                end.Append(string.Concat(group.Select(t => "\n" + TypeWriter.Write(t.Parts))));
            }
            else if (blocks.TryGetValue(group.Key, out var block))
            {
                var indent = Syntax.Indent(source, block.SpanStart) + Indent;
                var body = string.Join("\n", group.Select(t => TypeWriter.Write(t.Parts, indent)));
                splice.Insert(Syntax.LineStart(source, block.CloseBraceToken.SpanStart), (block.Members.Count > 0 ? "\n" : "") + body);
            }
            else if (group.Key.Length == 0)
            {
                end.Append(string.Concat(group.Select(t => "\n" + TypeWriter.Write(t.Parts))));
            }
            else
            {
                end.Append("\nnamespace ").Append(group.Key).Append("\n{\n")
                    .Append(string.Join("\n", group.Select(t => TypeWriter.Write(t.Parts, Indent)))).Append("}\n");
            }
        }

        if (end.Length > 0)
        {
            splice.Insert(text.Length, (text.Length == 0 || text.EndsWith('\n') ? "" : "\n") + end);
        }

        return splice.Apply(text);
    }

    /// <summary>Adds the using directives of the code that the text does not have, after its last using directive.</summary>
    public static string AddUsings(string text, IReadOnlyList<string> usings)
    {
        var root = Parse(text);
        var existing = root.Usings.Select(u => u.WithoutTrivia().NormalizeWhitespace().ToFullString()).ToHashSet(StringComparer.Ordinal);
        var missing = CsdWriter.Usings(usings).Where(u => u != "using Csd;" && !existing.Contains(u)).ToList();
        if (missing.Count == 0)
        {
            return text;
        }

        var splice = new Splice();
        var lines = string.Concat(missing.Select(u => u + "\n"));
        if (root.Usings.Count > 0)
        {
            var source = SourceText.From(text);
            var line = source.Lines.GetLineFromPosition(root.Usings[^1].Span.End);
            splice.Insert(line.EndIncludingLineBreak, (line.EndIncludingLineBreak == line.End ? "\n" : "") + lines);
        }
        else
        {
            splice.Insert(0, lines + "\n");
        }

        return splice.Apply(text);
    }

    /// <summary>Adds <paramref name="patterns"/> to the last <c>Include</c> attribute of the text.</summary>
    public static string AddIncludes(string text, AttributeSyntax include, IReadOnlyList<string> patterns)
    {
        if (patterns.Count == 0 || include.ArgumentList is not { } arguments)
        {
            return text;
        }

        var splice = new Splice();
        var added = string.Join(", ", patterns.Select(p => $"\"{p}\""));
        splice.Insert(arguments.CloseParenToken.SpanStart, (arguments.Arguments.Count > 0 ? ", " : "") + added);
        return splice.Apply(text);
    }

    private static CompilationUnitSyntax Parse(string text) => CSharpSyntaxTree.ParseText(text, Syntax.Options).GetCompilationUnitRoot();

    private static void Collect(SyntaxList<MemberDeclarationSyntax> members, string ns, Dictionary<string, NamespaceDeclarationSyntax> blocks)
    {
        foreach (var block in members.OfType<NamespaceDeclarationSyntax>())
        {
            var name = ns.Length == 0 ? Names.Clean(block.Name) : $"{ns}.{Names.Clean(block.Name)}";
            blocks.TryAdd(name, block);
            Collect(block.Members, name, blocks);
        }
    }

    /// <summary><c>namespace A;</c> → <c>namespace A { … }</c>: the lines after it are indented.</summary>
    private static string ToBlock(string text, FileScopedNamespaceDeclarationSyntax fileScoped)
    {
        var source = SourceText.From(text);
        var line = source.Lines.GetLineFromPosition(fileScoped.SemicolonToken.SpanStart);
        var sb = new StringBuilder();
        sb.Append(text, 0, fileScoped.SemicolonToken.SpanStart).Append(text, fileScoped.SemicolonToken.Span.End, line.End - fileScoped.SemicolonToken.Span.End).Append("\n{\n");
        foreach (var rest in source.Lines.Where(l => l.LineNumber > line.LineNumber))
        {
            var content = source.ToString(rest.Span);
            sb.Append(content.Trim().Length == 0 ? "" : Indent + content).Append('\n');
        }

        var result = sb.ToString().TrimEnd('\n') + "\n}\n";
        return Splice.LineBreak(text) == "\n" ? result : result.ReplaceLineEndings("\r\n");
    }
}
