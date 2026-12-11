using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary>Type edits (diagram-contract 5.2): <c>addType</c>, <c>deleteType</c>, <c>removeBaseType</c>, <c>renameType</c>.</summary>
internal static class TypeHandlers
{
    /// <summary>Contextual keywords C# does not allow as a type name (CS9029 and others).</summary>
    private static readonly HashSet<string> NotTypeNames = new(StringComparer.Ordinal) { "record", "required", "file", "scoped", "var", "dynamic", "_" };

    /// <summary>A C# identifier that may name a type: no keyword, no <c>@</c>, none of the contextual keywords types cannot have.</summary>
    public static bool IsTypeName(string name) =>
        SyntaxFacts.IsValidIdentifier(name) && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None && !NotTypeNames.Contains(name);

    /// <summary>Renames the type and every reference to it in the file (D-183).</summary>
    public static string Rename(RenameTypeEdit edit, EditContext c)
    {
        var type = c.Model.FindType(edit.Box) ?? throw EditFailure.Invalid($"Unknown box '{edit.Box}'.");
        return TypeRenamer.Rename(c.Text, c.Model, type, edit.Name);
    }

    /// <summary>A new empty <c>public</c> type with <c>[Position(x, y)]</c> after the last top-level type (D-179, D-180).</summary>
    public static string Add(AddTypeEdit edit, EditContext c)
    {
        var name = edit.Name;
        if (!IsTypeName(name))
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

    /// <summary>Removes the base-list entry an inheritance edge is drawn for, and its type-level routing (D-177).</summary>
    public static string RemoveBase(RemoveBaseTypeEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        if (e.Edge.Kind is not (EdgeKind.Generalization or EdgeKind.Realization) || e.Target is not { } target)
        {
            throw EditFailure.Invalid($"Edge '{edit.Edge}' is not a generalization or realization.");
        }

        // The written entry, or one naming the same box with the same type arguments (another part, another spelling).
        return BaseLists.Remove(c.Text, e.Origin.OwnerId, (reference, type, resolver) => Same(reference, target, type, resolver));
    }

    /// <summary>Same text, or the same declared type with the same type arguments, recursively.</summary>
    private static bool Same(TypeRef a, TypeRef b, TypeDecl context, TypeResolver resolver) =>
        Plain(a.Text) == Plain(b.Text)
        || (resolver.Resolve(a, context) is { } id && id == resolver.Resolve(b, context)
            && a.Arguments.Count == b.Arguments.Count && a.Arguments.Zip(b.Arguments).All(p => Same(p.First, p.Second, context, resolver)));

    /// <summary>Removes every part of a type with its nested types, and the base-list entries naming them (D-178).</summary>
    public static string Delete(DeleteTypeEdit edit, EditContext c)
    {
        var type = c.Model.FindType(edit.Box) ?? throw EditFailure.Invalid($"Unknown box '{edit.Box}'.");
        var gone = new HashSet<string>(StringComparer.Ordinal) { type.Id };
        while (c.Model.Types.FirstOrDefault(t => t.ContainingTypeId is { } outer && gone.Contains(outer) && !gone.Contains(t.Id)) is { } nested)
        {
            gone.Add(nested.Id);
        }

        var text = c.Text;
        foreach (var other in c.Model.Types.Where(t => !gone.Contains(t.Id)))
        {
            text = BaseLists.Remove(text, other.Id, (reference, owner, resolver) => resolver.Resolve(reference, owner) is { } id && gone.Contains(id));
        }

        var model = CsdParser.Parse(text);
        var source = model.Tree.GetText();
        var spans = model.FindType(type.Id)!.Parts.Select(p => Lines(source, p)).OrderBy(s => s.Start).ToList();
        return source.WithChanges(spans.Select(s => new TextChange(s, ""))).ToString();
    }

    /// <summary>A declaration with its doc comment, as whole lines when it stands alone on them, and one blank line next to it.</summary>
    private static TextSpan Lines(SourceText source, MemberDeclarationSyntax part)
    {
        var doc = part.GetLeadingTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));
        var start = doc.IsKind(SyntaxKind.None) ? part.SpanStart : doc.FullSpan.Start;
        var end = part.Span.End;
        var first = source.Lines.GetLineFromPosition(start);
        var last = source.Lines.GetLineFromPosition(end);
        if (!Blank(source, TextSpan.FromBounds(first.Start, start)) || !Blank(source, TextSpan.FromBounds(end, last.End)))
        {
            // Shares a line with other code: the spaces after it go too, or before it when nothing follows on the line.
            var after = end;
            while (after < last.End && source[after] is ' ' or '\t')
            {
                after++;
            }

            if (after < last.End)
            {
                return TextSpan.FromBounds(start, after);
            }

            while (start > first.Start && source[start - 1] is ' ' or '\t')
            {
                start--;
            }

            return TextSpan.FromBounds(start, end);
        }

        (start, end) = (first.Start, last.EndIncludingLineBreak);
        var blankBefore = first.LineNumber > 0 && Blank(source, source.Lines[first.LineNumber - 1].Span);
        // The line after the declaration, if there is text after it.
        TextLine? next = end < source.Length ? source.Lines.GetLineFromPosition(end) : null;
        if ((blankBefore || first.LineNumber == 0) && next is { } blank && Blank(source, blank.Span))
        {
            end = blank.EndIncludingLineBreak;
        }
        else if (blankBefore && (next is null || source.ToString(next.Value.Span).TrimStart().StartsWith('}')))
        {
            // Last in its file or block: the blank line above goes instead of leaving one before the end.
            start = source.Lines[first.LineNumber - 1].Start;
        }

        return TextSpan.FromBounds(start, end);
    }

    private static bool Blank(SourceText source, TextSpan span) => source.ToString(span).All(char.IsWhiteSpace);

    private static string Plain(string text) => string.Concat(text.Where(ch => !char.IsWhiteSpace(ch)));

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
