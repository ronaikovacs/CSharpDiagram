using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// Writes diagram attributes into the text with one span change per call, from a fresh parse (spike T-0002, approach b).
/// The tree is only read, so formatting, comments and line endings outside the change stay as they are. Every method takes
/// a text and returns the new text; owners are found by id.
/// </summary>
internal static class AttributeWriter
{
    /// <summary>
    /// Replaces the arguments of the last attribute matching <paramref name="match"/> (the one that counts, last wins),
    /// or adds <c>name(arguments)</c> when there is none.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="owner">Where the attribute belongs.</param>
    /// <param name="name">Attribute name without namespace, e.g. <c>Position</c>.</param>
    /// <param name="arguments">Argument text without parentheses, or null for none (<c>Collapsed</c>).</param>
    /// <param name="match">Which existing attribute is replaced.</param>
    /// <param name="typeArgument">Type argument text for the generic form (<c>From&lt;IFoo&gt;</c>), or null.</param>
    public static string Set(string text, Owner owner, string name, string? arguments, Func<A, bool> match, string? typeArgument = null)
    {
        var target = Target.Of(text, owner);
        var existing = target.Attributes.LastOrDefault(match);
        return existing is null
            ? Add(text, owner, name, arguments, typeArgument)
            : Replace(target, existing.Syntax, name, arguments, typeArgument);
    }

    /// <summary>Adds <c>name(arguments)</c> to the owner (D-39) and <c>using Csd;</c> if it is missing.</summary>
    public static string Add(string text, Owner owner, string name, string? arguments, string? typeArgument = null)
    {
        var target = Target.Of(text, owner);
        var attribute = Format(target, name, arguments, typeArgument);
        var change = target.Owner is Owner.File ? AddToFile(target, attribute) : AddToDeclaration(target, attribute);
        return EnsureUsing(Apply(target, change));
    }

    /// <summary>
    /// Sets a file setting (diagram-contract 5.2): one attribute in the first <c>[diagram: …]</c> list, none in the other lists.
    /// An attribute already in the first list keeps its place; otherwise it is added there (a list is added when there is none).
    /// </summary>
    public static string SetFileSetting(string text, Func<A, bool> match, string name, string? arguments)
    {
        var target = Target.Of(text, Owner.FileLevel);
        var existing = target.Attributes.FirstOrDefault(match);
        if (existing is null || target.Model.File.Lists.Count == 0 || existing.Syntax.Parent != target.Model.File.Lists[0])
        {
            return Add(RemoveAll(text, Owner.FileLevel, match), Owner.FileLevel, name, arguments);
        }

        text = Replace(target, existing.Syntax, name, arguments, null);
        while (Target.Of(text, Owner.FileLevel).Attributes.Count(match) > 1)
        {
            text = RemoveAt(text, Owner.FileLevel, match, 1);
        }

        return text;
    }

    /// <summary>Removes every attribute matching <paramref name="match"/>; the text is unchanged if there is none.</summary>
    public static string RemoveAll(string text, Owner owner, Func<A, bool> match)
    {
        while (true)
        {
            var target = Target.Of(text, owner);
            var attribute = target.Attributes.FirstOrDefault(match);
            if (attribute is null)
            {
                return text;
            }

            text = Apply(target, Remove(target, attribute.Syntax));
        }
    }

    /// <summary>Removes the <paramref name="index"/>-th attribute (in file order) that matches.</summary>
    public static string RemoveAt(string text, Owner owner, Func<A, bool> match, int index)
    {
        var target = Target.Of(text, owner);
        var attribute = target.Attributes.Where(match).ElementAtOrDefault(index) ?? throw EditFailure.Invalid("The attribute no longer exists.");
        return Apply(target, Remove(target, attribute.Syntax));
    }

    /// <summary>Replaces the arguments of the <paramref name="index"/>-th attribute that matches.</summary>
    public static string ReplaceAt(string text, Owner owner, Func<A, bool> match, int index, string name, string? arguments)
    {
        var target = Target.Of(text, owner);
        var attribute = target.Attributes.Where(match).ElementAtOrDefault(index) ?? throw EditFailure.Invalid("The attribute no longer exists.");
        return Replace(target, attribute.Syntax, name, arguments, null);
    }

    /// <summary>Replaces the arguments of the <paramref name="index"/>-th attribute that matches, computed from the current argument texts.</summary>
    public static string ReplaceAt(string text, Owner owner, Func<A, bool> match, int index, string name, Func<IReadOnlyList<string>, string> arguments)
    {
        var target = Target.Of(text, owner);
        var attribute = target.Attributes.Where(match).ElementAtOrDefault(index) ?? throw EditFailure.Invalid("The attribute no longer exists.");
        var current = attribute.Syntax.ArgumentList?.Arguments.Select(a => a.ToString()).ToList() ?? [];
        return Replace(target, attribute.Syntax, name, arguments(current), null);
    }

    /// <summary>Renames the last attribute that matches, keeping its arguments (<c>Aggregation("1")</c> → <c>Composition("1")</c>).</summary>
    public static string Rename(string text, Owner owner, Func<A, bool> match, string name)
    {
        var target = Target.Of(text, owner);
        var attribute = target.Attributes.LastOrDefault(match) ?? throw EditFailure.Invalid("The attribute no longer exists.");
        // A qualified name (Csd.Composition) keeps its qualifier; only the simple name changes.
        return attribute.Syntax.Name is QualifiedNameSyntax qualified
            ? Apply(target, new TextChange(qualified.Right.Span, name))
            : Apply(target, new TextChange(attribute.Syntax.Name.Span, Format(target, name, null, null)));
    }

    /// <summary>C# string literal for <paramref name="value"/>.</summary>
    public static string Literal(string value)
    {
        var escaped = value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal)
            .Replace("\u0085", "\\u0085", StringComparison.Ordinal)
            .Replace("\u2028", "\\u2028", StringComparison.Ordinal)
            .Replace("\u2029", "\\u2029", StringComparison.Ordinal);
        return $"\"{escaped}\"";
    }

    // --- Changes -------------------------------------------------------------------------------

    private static string Replace(Target target, AttributeSyntax syntax, string name, string? arguments, string? typeArgument)
    {
        // The name is rewritten only when the generic form changes; otherwise only the argument list is.
        var currentGeneric = NameOf(syntax) is GenericNameSyntax;
        if (currentGeneric != (typeArgument is not null) || (typeArgument is not null && ((GenericNameSyntax)NameOf(syntax)).TypeArgumentList.Arguments.ToString() != typeArgument))
        {
            return Apply(target, new TextChange(syntax.Span, Format(target, name, arguments, typeArgument)));
        }

        var newArguments = arguments is null ? "" : $"({arguments})";
        return syntax.ArgumentList is { } list
            ? Apply(target, new TextChange(list.Span, newArguments))
            : Apply(target, new TextChange(new TextSpan(syntax.Name.Span.End, 0), newArguments));
    }

    private static TextChange AddToDeclaration(Target target, string attribute)
    {
        var host = target.Host!;
        var lists = AttributeLists(host);
        var diagramList = lists.FirstOrDefault(l => l.Target is null && l.Attributes.Any(IsDiagram));
        if (diagramList is not null)
        {
            return new TextChange(new TextSpan(diagramList.CloseBracketToken.SpanStart, 0), $", {attribute}");
        }

        // A new list on its own line above the declaration (after its doc comment and existing lists), or inline.
        var token = lists.Count > 0 ? lists[^1].GetLastToken().GetNextToken() : host.GetFirstToken();
        var line = target.Source.Lines.GetLineFromPosition(token.SpanStart);
        var before = target.Source.ToString(TextSpan.FromBounds(line.Start, token.SpanStart));
        if (before.All(char.IsWhiteSpace) && host is not ParameterSyntax)
        {
            return new TextChange(new TextSpan(line.Start, 0), $"{before}[{attribute}]{target.Newline}");
        }

        return new TextChange(new TextSpan(token.SpanStart, 0), $"[{attribute}] ");
    }

    private static TextChange AddToFile(Target target, string attribute)
    {
        if (target.Model.File.Lists.Count > 0)
        {
            return new TextChange(new TextSpan(target.Model.File.Lists[0].CloseBracketToken.SpanStart, 0), $", {attribute}");
        }

        // After the last using directive (one blank line), else at the top.
        var root = (CompilationUnitSyntax)target.Model.Tree.GetRoot();
        var nl = target.Newline;
        if (root.Usings.Count > 0)
        {
            var line = target.Source.Lines.GetLineFromPosition(root.Usings[^1].Span.End);
            return new TextChange(new TextSpan(line.EndIncludingLineBreak, 0), $"{(line.EndIncludingLineBreak == line.End ? nl : "")}{nl}[diagram: {attribute}]{nl}");
        }

        return new TextChange(new TextSpan(0, 0), $"[diagram: {attribute}]{nl}{nl}");
    }

    private static TextChange Remove(Target target, AttributeSyntax syntax)
    {
        var list = (AttributeListSyntax)syntax.Parent!;
        if (list.Attributes.Count > 1)
        {
            var index = list.Attributes.IndexOf(syntax);
            var span = index == 0
                ? TextSpan.FromBounds(syntax.SpanStart, list.Attributes[1].SpanStart)
                : TextSpan.FromBounds(list.Attributes[index - 1].Span.End, syntax.Span.End);
            return new TextChange(span, KeptComments(list, span, index == 0 ? "" : " "));
        }

        // The last attribute of its list: the whole list goes, with its line if it stands alone there (trailing comment included).
        var source = target.Source;
        var first = source.Lines.GetLineFromPosition(list.SpanStart);
        var last = source.Lines.GetLineFromPosition(list.Span.End);
        var before = source.ToString(TextSpan.FromBounds(first.Start, list.SpanStart));
        var after = source.ToString(TextSpan.FromBounds(list.Span.End, last.End)).Trim();
        if (before.All(char.IsWhiteSpace) && after.Length == 0)
        {
            return new TextChange(TextSpan.FromBounds(first.Start, last.EndIncludingLineBreak), "");
        }

        if (before.All(char.IsWhiteSpace) && after.StartsWith("//", StringComparison.Ordinal))
        {
            // Keep the user's comment on its own line.
            return new TextChange(TextSpan.FromBounds(list.SpanStart, last.End), after);
        }

        var end = list.Span.End;
        while (end < source.Length && source[end] is ' ' or '\t')
        {
            end++;
        }

        return new TextChange(TextSpan.FromBounds(list.SpanStart, end), "");
    }

    private static string EnsureUsing(string text)
    {
        var model = CsdParser.Parse(text);
        if (model.Usings.Any(u => u.Name == DiagramAttributeCatalog.Namespace && u.Alias is null && !u.IsStatic))
        {
            return text;
        }

        var root = (CompilationUnitSyntax)model.Tree.GetRoot();
        var source = model.Tree.GetText();
        var nl = Target.NewlineOf(text);
        var local = root.Usings.FirstOrDefault(u => u.GlobalKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.None));
        if (local is not null || root.Usings.Count > 0)
        {
            // Global usings must come first: insert before the first non-global using, else after the last global one.
            var line = local is not null
                ? source.Lines.GetLineFromPosition(local.SpanStart)
                : source.Lines.GetLineFromPosition(root.Usings[^1].Span.End);
            if (local is null)
            {
                return source.WithChanges(new TextChange(new TextSpan(line.EndIncludingLineBreak, 0), $"{(line.EndIncludingLineBreak == line.End ? nl : "")}using {DiagramAttributeCatalog.Namespace};{nl}")).ToString();
            }

            return source.WithChanges(new TextChange(new TextSpan(line.Start, 0), $"using {DiagramAttributeCatalog.Namespace};{nl}")).ToString();
        }

        return $"using {DiagramAttributeCatalog.Namespace};{nl}{nl}{text}";
    }

    private static string Apply(Target target, TextChange change) => target.Source.WithChanges(change).ToString();

    /// <summary>The attribute text; qualified with <c>Csd.</c> when the model declares a type of the same name (csd-syntax 4.1).</summary>
    private static string Format(Target target, string name, string? arguments, string? typeArgument)
    {
        var qualified = target.Model.Types.Any(t => t.Name == name) ? $"{DiagramAttributeCatalog.Namespace}.{name}" : name;
        var generic = typeArgument is null ? "" : $"<{typeArgument}>";
        return arguments is null ? $"{qualified}{generic}" : $"{qualified}{generic}({arguments})";
    }

    private static SimpleNameSyntax NameOf(AttributeSyntax syntax) => syntax.Name switch
    {
        QualifiedNameSyntax q => q.Right,
        AliasQualifiedNameSyntax a => a.Name,
        SimpleNameSyntax s => s,
        _ => throw new InvalidOperationException(),
    };

    /// <summary>A diagram attribute: a catalog name, unqualified or qualified with <c>Csd</c> (an alias of it counts too).</summary>
    private static bool IsDiagram(AttributeSyntax attribute)
    {
        var qualifier = attribute.Name switch
        {
            QualifiedNameSyntax q => q.Left.ToString(),
            AliasQualifiedNameSyntax a => a.Alias.Identifier.ValueText == "global" ? null : a.Alias.Identifier.ValueText,
            _ => null,
        };
        return DiagramAttributeCatalog.Find(NameOf(attribute).Identifier.ValueText) is not null
            && (qualifier is null or DiagramAttributeCatalog.Namespace || qualifier.Length <= 2 && char.IsUpper(qualifier[0]) && attribute.SyntaxTree.GetRoot().DescendantNodes().OfType<UsingDirectiveSyntax>().Any(u => u.Alias?.Name.Identifier.ValueText == qualifier && u.Name?.ToString() == DiagramAttributeCatalog.Namespace));
    }

    /// <summary>Comments inside a removed span, kept so a removal never deletes the user's words.</summary>
    private static string KeptComments(AttributeListSyntax list, TextSpan span, string separator)
    {
        var comments = list.DescendantTrivia(span)
            .Where(t => t.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.MultiLineCommentTrivia) || t.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SingleLineCommentTrivia))
            .Where(t => span.Contains(t.Span))
            .Select(t => t.ToString())
            .ToList();
        return comments.Count == 0 ? "" : $"{separator}{string.Join(" ", comments)}{(separator.Length == 0 ? " " : "")}";
    }

    private static SyntaxList<AttributeListSyntax> AttributeLists(SyntaxNode host) => host switch
    {
        MemberDeclarationSyntax m => m.AttributeLists,
        ParameterSyntax p => p.AttributeLists,
        _ => default,
    };

    /// <summary>A fresh parse of the text and the owner's attributes and declaration.</summary>
    private sealed record Target(CsdModel Model, SourceText Source, Owner Owner, IReadOnlyList<A> Attributes, SyntaxNode? Host, string Newline)
    {
        public static Target Of(string text, Owner owner)
        {
            var model = CsdParser.Parse(text);
            var source = model.Tree.GetText();
            var nl = NewlineOf(text);
            switch (owner)
            {
                case Owner.File:
                    return new Target(model, source, owner, model.File.Attributes, null, nl);
                case Owner.Type t:
                {
                    var type = model.FindType(t.Id) ?? throw EditFailure.Invalid($"Unknown type '{t.Id}'.");
                    var host = type.Parts.FirstOrDefault(p => p.AttributeLists.Any(l => l.Attributes.Any(IsDiagram))) ?? type.Parts[0];
                    return new Target(model, source, owner, type.Attributes, host, nl);
                }

                case Owner.Member m:
                {
                    var member = model.FindType(m.TypeId)?.Members.FirstOrDefault(x => x.Id == m.Id) ?? throw EditFailure.Invalid($"Unknown member '{m.Id}'.");
                    var host = member.Syntax?.AncestorsAndSelf().FirstOrDefault(n => n is MemberDeclarationSyntax or ParameterSyntax)
                        ?? throw EditFailure.Invalid($"Member '{m.Id}' has no declaration to write on.");
                    return new Target(model, source, owner, member.Attributes, host, nl);
                }

                default:
                    throw new InvalidOperationException();
            }
        }

        public static string NewlineOf(string text) =>
            text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : text.Contains('\n', StringComparison.Ordinal) ? "\n" : Environment.NewLine;
    }
}
