using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary><c>editMember</c> and <c>deleteMember</c> (diagram-contract 5.2, D-149, D-161).</summary>
internal static class EditMemberHandler
{
    /// <summary>Modifiers the spec does not describe; kept as written (D-161).</summary>
    private static readonly string[] KeptModifiers = ["new", "sealed", "required", "async", "extern", "volatile", "unsafe", "readonly"];

    public static string Edit(EditMemberEdit edit, EditContext c)
    {
        var (_, type, member) = Elements.Find(c, edit.Member);
        var old = Editable(member);
        var spec = edit.Spec;
        MemberWriter.Check(spec, type, old, c.Model);
        var source = c.Model.Tree.GetText();
        var newline = source.ToString().Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

        string text;
        if (old.Syntax is EnumMemberDeclarationSyntax literal)
        {
            text = source.WithChanges(new TextChange(literal.Identifier.Span, spec.Name)).ToString();
        }
        else if (old.Syntax is VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: > 1 } variables } variable)
        {
            // D-161: a field declaring several variables is split; the edited one gets its own declaration.
            var declaration = (MemberDeclarationSyntax)variables.Parent!;
            var copy = Declaration(spec, type, old) + "";
            var attributes = string.Concat(declaration.AttributeLists.Select(l => l.ToString() + " "));
            var indent = Indentation(source, declaration.SpanStart);
            var removal = RemoveVariable(variables, variable);
            text = source.WithChanges(removal, new TextChange(new TextSpan(declaration.Span.End, 0), $"{newline}{indent}{attributes}{copy}")).ToString();
        }
        else
        {
            var node = DeclarationOf(old);
            var start = node.Modifiers.Count > 0 ? node.Modifiers[0].SpanStart : FirstTokenAfterAttributes(node).SpanStart;
            text = source.WithChanges(new TextChange(TextSpan.FromBounds(start, node.Span.End), Declaration(spec, type, old))).ToString();
        }

        if (MemberWriter.HasNewDuplicate(type, text))
        {
            throw EditFailure.Invalid($"'{type.Name}' already has a method '{spec.Name}' with these parameter types.");
        }

        return text;
    }

    public static string Delete(DeleteMemberEdit edit, EditContext c)
    {
        var (_, _, member) = Elements.Find(c, edit.Member);
        var old = Editable(member);
        var source = c.Model.Tree.GetText();
        return old.Syntax switch
        {
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: > 1 } variables } variable =>
                source.WithChanges(RemoveVariable(variables, variable)).ToString(),
            EnumMemberDeclarationSyntax literal => source.WithChanges(RemoveLiteral(literal)).ToString(),
            _ => source.WithChanges(RemoveNode(DeclarationOf(old), source)).ToString(),
        };
    }

    /// <summary>The member if <c>editMember</c> / <c>deleteMember</c> apply to it (the model's <c>spec</c> is present, D-159).</summary>
    private static MemberDecl Editable(MemberDecl? member)
    {
        if (member is null || member.IsSynthesized || member.Syntax is null || member.Name.Contains('.', StringComparison.Ordinal) || member.Modifiers.Contains("partial")
            || member.Kind is not (MemberKind.Field or MemberKind.Property or MemberKind.Method or MemberKind.Event or MemberKind.EnumLiteral))
        {
            throw EditFailure.Invalid("Only fields, properties, methods, events and enum literals declared in the type can be changed or deleted here.");
        }

        return member;
    }

    /// <summary>The new declaration, keeping what the spec does not describe while the kind stays the same (D-161).</summary>
    private static string Declaration(MemberSpec spec, TypeDecl type, MemberDecl old)
    {
        var written = MemberWriter.Declaration(spec, type);
        var node = DeclarationOf(old);
        var sameKind = KindOf(old) == spec.Kind;

        // Other modifiers stay, right after the access keywords; const stays while the member stays static.
        // readonly on a field is the spec's isReadonly; on struct members it is kept. Field-only modifiers do not survive a kind change.
        var kept = node.Modifiers.Select(m => m.ValueText).Where(m => KeptModifiers.Contains(m))
            .Where(m => !(m == "readonly" && spec.Kind == MemberSpecKind.Field) && (sameKind || m is not ("volatile" or "readonly"))).ToList();
        var isConst = sameKind && spec.Kind == MemberSpecKind.Field && node.Modifiers.Any(SyntaxKind.ConstKeyword) && spec.IsStatic == true;
        written = Modifiers(written, type, kept, isConst);
        // A member that becomes abstract loses its bodies and initializer.
        if (!sameKind || (spec.Modifier == MemberModifier.Abstract && !node.Modifiers.Any(SyntaxKind.AbstractKeyword)))
        {
            return written;
        }

        switch (node, old.Syntax)
        {
            case (BaseFieldDeclarationSyntax, VariableDeclaratorSyntax { Initializer: { } initializer }):
                return written[..^1] + " " + initializer + ";";
            case (PropertyDeclarationSyntax property, _):
            {
                var head = written[..written.LastIndexOf(" {", StringComparison.Ordinal)];
                var accessors = old.Accessors.Contains("init") ? PropertyAccessors.GetInit : old.Accessors.Contains("set") ? PropertyAccessors.GetSet : PropertyAccessors.Get;
                var body = spec.Accessors is { } wanted && wanted != accessors
                    ? " " + MemberWriter.Accessors(wanted)
                    : property.AccessorList is { } list ? " " + list : " " + property.ExpressionBody + ";";
                return head + body + (property.Initializer is { } init ? " " + init + ";" : "");
            }

            case (EventDeclarationSyntax @event, _):
                return written[..^1] + " " + @event.AccessorList;
            case (MethodDeclarationSyntax method, _):
                return Method(spec, written, method);
            default:
                return written;
        }
    }

    /// <summary>A method keeps its type parameters, constraints, body and, per parameter name, modifiers, attributes and defaults (D-161).</summary>
    private static string Method(MemberSpec spec, string written, MethodDeclarationSyntax method)
    {
        // The name, not the first parenthesis: the return type may be a tuple.
        var open = written.LastIndexOf(" " + spec.Name + "(", StringComparison.Ordinal) + 1 + spec.Name.Length;
        var head = written[..open] + (method.TypeParameterList?.ToString() ?? "");
        var parameters = (spec.Parameters ?? []).Select(p =>
        {
            var before = method.ParameterList.Parameters.FirstOrDefault(o => o.Identifier.ValueText == p.Name);
            if (before is null)
            {
                return $"{p.Type.Trim()} {p.Name}";
            }

            var attributes = string.Concat(before.AttributeLists.Select(l => l + " "));
            var modifiers = string.Concat(before.Modifiers.Select(m => m.ValueText + " "));
            return $"{attributes}{modifiers}{p.Type.Trim()} {p.Name}{(before.Default is { } d ? " " + d : "")}";
        });
        var constraints = string.Concat(method.ConstraintClauses.Select(cl => " " + cl));
        var body = method.Body is { } block ? " " + block : method.ExpressionBody is { } arrow ? " " + arrow + ";" : ";";
        return $"{head}({string.Join(", ", parameters)}){constraints}{body}";
    }

    private static string Modifiers(string written, TypeDecl type, IReadOnlyList<string> kept, bool isConst)
    {
        if (isConst)
        {
            written = written.Replace(" static ", " const ", StringComparison.Ordinal);
            written = written.StartsWith("static ", StringComparison.Ordinal) ? "const " + written["static ".Length..] : written;
            written = written.Replace(" readonly ", " ", StringComparison.Ordinal);
        }

        if (kept.Count == 0)
        {
            return written;
        }

        // After the access keywords (none in an interface).
        var access = new[] { "public ", "private ", "protected ", "internal " };
        var at = 0;
        while (access.FirstOrDefault(a => written[at..].StartsWith(a, StringComparison.Ordinal)) is { } word)
        {
            at += word.Length;
        }

        return written[..at] + string.Join(" ", kept) + " " + written[at..];
    }

    private static MemberSpecKind KindOf(MemberDecl member) => member.Kind switch
    {
        MemberKind.Field => MemberSpecKind.Field,
        MemberKind.Property => MemberSpecKind.Property,
        MemberKind.Method => MemberSpecKind.Method,
        MemberKind.Event => MemberSpecKind.Event,
        _ => MemberSpecKind.Literal,
    };

    private static MemberDeclarationSyntax DeclarationOf(MemberDecl member) => member.Syntax switch
    {
        VariableDeclaratorSyntax v => v.Ancestors().OfType<MemberDeclarationSyntax>().First(),
        MemberDeclarationSyntax m => m,
        _ => throw EditFailure.Invalid($"'{member.Name}' has no declaration to change."),
    };

    private static SyntaxToken FirstTokenAfterAttributes(MemberDeclarationSyntax node) =>
        node.AttributeLists.Count > 0 ? node.AttributeLists[^1].GetLastToken().GetNextToken() : node.GetFirstToken();

    /// <summary>Removes one variable of a multi-variable declaration with its separator.</summary>
    private static TextChange RemoveVariable(VariableDeclarationSyntax variables, VariableDeclaratorSyntax variable)
    {
        var list = variables.Variables;
        var index = list.IndexOf(variable);
        var span = index < list.SeparatorCount
            ? TextSpan.FromBounds(variable.SpanStart, list[index + 1].SpanStart)
            : TextSpan.FromBounds(list.GetSeparator(index - 1).SpanStart, variable.Span.End);
        return new TextChange(span, "");
    }

    private static TextChange RemoveLiteral(EnumMemberDeclarationSyntax literal)
    {
        var list = ((EnumDeclarationSyntax)literal.Parent!).Members;
        var index = list.IndexOf(literal);
        if (list.Count == 1)
        {
            var end = list.SeparatorCount > 0 ? list.GetSeparator(0).Span.End : literal.Span.End;
            return new TextChange(TextSpan.FromBounds(literal.SpanStart, end), "");
        }

        var span = index < list.Count - 1
            ? TextSpan.FromBounds(literal.FullSpan.Start, list[index + 1].FullSpan.Start)
            : TextSpan.FromBounds(list.GetSeparator(index - 1).SpanStart, index < list.SeparatorCount ? list.GetSeparator(index).Span.End : literal.Span.End);
        return new TextChange(span, "");
    }

    /// <summary>A declaration with its attributes, doc comment and line; on a shared line only the declaration and one space before it.</summary>
    private static TextChange RemoveNode(MemberDeclarationSyntax node, SourceText source)
    {
        var line = source.Lines.GetLineFromPosition(node.SpanStart);
        var before = source.ToString(TextSpan.FromBounds(line.Start, node.SpanStart));
        var endLine = source.Lines.GetLineFromPosition(node.Span.End);
        var after = source.ToString(TextSpan.FromBounds(node.Span.End, endLine.End));
        // A comment after the declaration belongs to it.
        var rest = after.Trim();
        if (before.Trim().Length > 0 || (rest.Length > 0 && !rest.StartsWith("//", StringComparison.Ordinal)))
        {
            var start = node.SpanStart > 0 && source[node.SpanStart - 1] == ' ' ? node.SpanStart - 1 : node.SpanStart;
            return new TextChange(TextSpan.FromBounds(start, node.Span.End), "");
        }

        // Doc comments and other comment lines directly above belong to the declaration.
        var first = node.GetLeadingTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));
        var startLine = first == default ? line : source.Lines.GetLineFromPosition(first.SpanStart);
        return new TextChange(TextSpan.FromBounds(startLine.Start, endLine.EndIncludingLineBreak), "");
    }

    private static string Indentation(SourceText source, int position)
    {
        var line = source.Lines.GetLineFromPosition(position);
        var text = source.ToString(line.Span);
        return text[..(text.Length - text.TrimStart().Length)];
    }
}
