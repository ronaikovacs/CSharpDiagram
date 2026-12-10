using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary>Type edits (diagram-contract 5.2): <c>addType</c>.</summary>
internal static class TypeHandlers
{
    /// <summary>Contextual keywords C# does not allow as a type name (CS9029 and others).</summary>
    private static readonly HashSet<string> NotTypeNames = new(StringComparer.Ordinal) { "record", "required", "file", "scoped", "var", "dynamic", "_" };

    /// <summary>A new empty <c>public</c> type with <c>[Position(x, y)]</c> after the last top-level type (D-179, D-180).</summary>
    public static string Add(AddTypeEdit edit, EditContext c)
    {
        var name = edit.Name;
        if (!SyntaxFacts.IsValidIdentifier(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || NotTypeNames.Contains(name))
        {
            throw EditFailure.Invalid($"'{name}' is not a valid type name.");
        }

        var (x, y) = (Coordinates.Whole(edit.X, c.Settings.Grid), Coordinates.Whole(edit.Y, c.Settings.Grid));
        var source = c.Model.Tree.GetText();
        var nl = c.Newline;
        var declaration = $"public {Keyword(edit.Shape)} {name} {{ }}";
        var (span, inserted) = Insertion(c.Model.Tree.GetRoot(), source, declaration, nl);
        var text = source.WithChanges(new TextChange(span, inserted)).ToString();
        var at = span.Start;

        var added = CsdParser.Parse(text).Types.FirstOrDefault(t => t.ContainingTypeId is null && t.Parts.Any(p => p.SpanStart >= at && p.SpanStart < at + inserted.Length))
            ?? throw new EditFailure(ErrorCodes.UnreadableText, "The new type cannot be placed; fix the syntax errors first.");
        if (c.Model.Types.Any(t => t.ContainingTypeId is null && t.Namespace == added.Namespace && t.Name == name && t.TypeParameters.Count == 0))
        {
            var where = added.Namespace.Length == 0 ? "the global namespace" : $"namespace '{added.Namespace}'";
            throw EditFailure.Invalid($"A type named '{name}' already exists in {where}.");
        }

        return AttributeWriter.Add(text, new Owner.Type(added.Id), "Position", $"{Coordinates.Int(x)}, {Coordinates.Int(y)}");
    }

    private static string Keyword(NewTypeShape shape) => shape switch
    {
        NewTypeShape.Class => "class",
        NewTypeShape.AbstractClass => "abstract class",
        NewTypeShape.StaticClass => "static class",
        NewTypeShape.Interface => "interface",
        NewTypeShape.Struct => "struct",
        NewTypeShape.Record => "record",
        NewTypeShape.RecordStruct => "record struct",
        NewTypeShape.Enum => "enum",
        _ => throw EditFailure.Invalid($"Unknown type shape '{shape}'."),
    };

    /// <summary>Where the declaration goes and the text inserted there: after the last top-level type, at its indentation; else at the end.</summary>
    private static (TextSpan Span, string Text) Insertion(SyntaxNode root, SourceText source, string declaration, string nl)
    {
        var last = root.DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .Where(n => n is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax && n.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .LastOrDefault();
        if (last is not null)
        {
            var first = source.Lines.GetLineFromPosition(last.SpanStart);
            var indent = source.ToString(TextSpan.FromBounds(first.Start, last.SpanStart));
            indent = indent.All(char.IsWhiteSpace) ? indent : "";
            var end = source.Lines.GetLineFromPosition(last.Span.End);
            var rest = source.ToString(TextSpan.FromBounds(last.Span.End, end.End)).Trim();
            if (rest.Length > 0 && !rest.StartsWith("//", StringComparison.Ordinal))
            {
                // More code on the line (a namespace's `}`, a block comment): the type goes right after the last one.
                return (new TextSpan(last.Span.End, 0), $"{nl}{nl}{indent}{declaration}{nl}");
            }

            return end.EndIncludingLineBreak > end.End
                ? (new TextSpan(end.EndIncludingLineBreak, 0), $"{nl}{indent}{declaration}{nl}")
                : (new TextSpan(end.End, 0), $"{nl}{nl}{indent}{declaration}");
        }

        // No type: at the end of the file, one blank line after the last text (trailing blank lines are replaced); a blank file is replaced.
        var text = source.ToString();
        var trimmed = text.TrimEnd();
        if (trimmed.Length == 0)
        {
            return (new TextSpan(0, text.Length), $"{declaration}{nl}");
        }

        return (TextSpan.FromBounds(trimmed.Length, text.Length), $"{nl}{nl}{declaration}{nl}");
    }
}
