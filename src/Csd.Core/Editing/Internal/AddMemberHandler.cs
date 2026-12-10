using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary><c>addMember</c> (diagram-contract 5.2, D-145–D-148).</summary>
internal static class AddMemberHandler
{
    public static string Add(AddMemberEdit edit, EditContext c)
    {
        var type = c.Model.FindType(edit.Box) ?? throw EditFailure.Invalid($"Unknown type '{edit.Box}'.");
        var spec = edit.Member;
        MemberWriter.Check(spec, type, null, c.Model);
        if (edit.EdgeKind is { } kind && (kind == MemberEdgeKind.None || spec.Kind is not (MemberSpecKind.Field or MemberSpecKind.Property)))
        {
            throw EditFailure.Invalid("Only a field or property can be added with an edge kind, and the kind cannot be 'none'.");
        }

        var part = type.Parts[0];
        var source = c.Model.Tree.GetText();
        var change = part is EnumDeclarationSyntax @enum
            ? Literal(@enum, spec.Name, source)
            : Insert((TypeDeclarationSyntax)part, MemberWriter.Declaration(spec, type), spec.Kind, source);
        var text = source.WithChanges(change).ToString();
        if (MemberWriter.HasDuplicate(text, type.Id))
        {
            throw EditFailure.Invalid($"'{type.Name}' already has a method '{spec.Name}' with these parameter types.");
        }

        if (edit.EdgeKind is MemberEdgeKind.Aggregation or MemberEdgeKind.Composition)
        {
            var added = CsdParser.Parse(text).FindType(type.Id)!.Members.Single(m => !type.Members.Any(o => o.Id == m.Id) && !m.IsSynthesized);
            text = AttributeWriter.Add(text, new Owner.Member(type.Id, added.Id), edit.EdgeKind.ToString()!, null);
        }

        return text;
    }

    /// <summary>D-148: after the last member of the same kind in the first part, otherwise at the end of the body.</summary>
    private static TextChange Insert(TypeDeclarationSyntax part, string declaration, MemberSpecKind kind, SourceText source)
    {
        var newline = source.ToString().Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        if (part.OpenBraceToken.IsMissing || part.OpenBraceToken.IsKind(SyntaxKind.None))
        {
            // `record R(int X);` or `class C;`: the body is created.
            var indent = Indentation(source, part.SpanStart);
            return new TextChange(part.SemicolonToken.Span, $"{newline}{indent}{{{newline}{indent}    {declaration}{newline}{indent}}}");
        }

        var oneLine = Line(source, part.OpenBraceToken.SpanStart) == Line(source, part.CloseBraceToken.SpanStart);
        var sameKind = part.Members.LastOrDefault(m => KindOf(m) == kind);
        if (oneLine)
        {
            // `class T { int A; }` stays on one line.
            var at = sameKind?.Span.End ?? (part.Members.LastOrDefault()?.Span.End ?? part.OpenBraceToken.Span.End);
            return new TextChange(new TextSpan(at, 0), " " + declaration);
        }

        var memberIndent = part.Members.Count > 0 ? Indentation(source, part.Members[0].SpanStart) : Indentation(source, part.CloseBraceToken.SpanStart) + "    ";
        if (sameKind is not null)
        {
            return new TextChange(new TextSpan(sameKind.Span.End, 0), $"{newline}{memberIndent}{declaration}");
        }

        var lineStart = source.Lines[Line(source, part.CloseBraceToken.SpanStart)].Start;
        var closeOnOwnLine = source.ToString(TextSpan.FromBounds(lineStart, part.CloseBraceToken.SpanStart)).Trim().Length == 0;
        return closeOnOwnLine
            ? new TextChange(new TextSpan(lineStart, 0), $"{memberIndent}{declaration}{newline}")
            : new TextChange(new TextSpan(part.CloseBraceToken.SpanStart, 0), $"{newline}{memberIndent}{declaration}{newline}");
    }

    /// <summary>An enum literal goes after the last one, on the same line when the enum is written on one line.</summary>
    private static TextChange Literal(EnumDeclarationSyntax @enum, string name, SourceText source)
    {
        var newline = source.ToString().Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var members = @enum.Members;
        var oneLine = Line(source, @enum.OpenBraceToken.SpanStart) == Line(source, @enum.CloseBraceToken.SpanStart);
        if (members.Count == 0)
        {
            return new TextChange(new TextSpan(@enum.OpenBraceToken.Span.End, 0), oneLine ? $" {name}" : $"{newline}{Indentation(source, @enum.CloseBraceToken.SpanStart)}    {name}");
        }

        var separator = oneLine ? " " : newline + Indentation(source, members[^1].SpanStart);
        return members.SeparatorCount == members.Count
            ? new TextChange(new TextSpan(members.GetSeparator(members.Count - 1).Span.End, 0), $"{separator}{name},")
            : new TextChange(new TextSpan(members[^1].Span.End, 0), $",{separator}{name}");
    }

    private static MemberSpecKind? KindOf(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax => MemberSpecKind.Field,
        PropertyDeclarationSyntax => MemberSpecKind.Property,
        EventFieldDeclarationSyntax or EventDeclarationSyntax => MemberSpecKind.Event,
        MethodDeclarationSyntax => MemberSpecKind.Method,
        _ => null,
    };

    private static int Line(SourceText source, int position) => source.Lines.GetLineFromPosition(position).LineNumber;

    private static string Indentation(SourceText source, int position)
    {
        var line = source.Lines.GetLineFromPosition(position);
        var text = source.ToString(line.Span);
        return text[..(text.Length - text.TrimStart().Length)];
    }
}
