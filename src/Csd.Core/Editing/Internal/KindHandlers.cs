using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary><c>setTypeKind</c> (diagram-contract 5.2, D-103): the keyword and the <c>abstract</c> / <c>static</c> modifiers of every part.</summary>
internal static class KindHandlers
{
    public static string SetTypeKind(SetTypeKindEdit edit, EditContext c)
    {
        var (_, type, member) = Elements.Find(c, edit.Box);
        if (member is not null)
        {
            throw EditFailure.Invalid($"'{edit.Box}' is not a type.");
        }

        var parts = type.Parts.OfType<TypeDeclarationSyntax>().ToList();
        if (parts.Count != type.Parts.Count)
        {
            throw EditFailure.Invalid("The kind of an enum or a delegate cannot be changed.");
        }

        if (edit.Shape is TypeShape.Interface or TypeShape.StaticClass && parts.Any(p => p.ParameterList is not null))
        {
            throw EditFailure.Invalid("A type with a primary constructor cannot become an interface or a static class.");
        }

        if (edit.Shape == TypeShape.Interface && parts.Any(p => p.OpenBraceToken.IsKind(SyntaxKind.None)))
        {
            throw EditFailure.Invalid("A type without a body cannot become an interface.");
        }

        if (c.Diagram.Model?.Boxes.FirstOrDefault(b => b.Id == type.Id)?.Shape == edit.Shape)
        {
            return c.Text;
        }

        // D-174: interface members are public, so a type with other members cannot become one.
        if (edit.Shape == TypeShape.Interface && type.Kind != Contracts.TypeKind.Interface
            && type.Members.FirstOrDefault(m => !m.IsSynthesized && !m.Name.Contains('.', StringComparison.Ordinal) && !(m.Kind == MemberKind.Constructor && m.IsStatic)
                && (m.Visibility != Visibility.Public || HasAccessorAccess(m))) is { } hidden)
        {
            var what = hidden.Visibility == Visibility.Public ? "has an accessor that is not public" : "is " + Words(hidden.Visibility);
            throw EditFailure.Invalid($"'{type.Name}.{hidden.Name}' {what}; interface members are public. Make it public first.");
        }

        var source = c.Model.Tree.GetText();
        var changes = parts.SelectMany(p => Changes(p, edit.Shape).Concat(KeptAccess(p, edit.Shape))).OrderBy(t => t.Span.Start).ToList();
        return source.WithChanges(changes).ToString();
    }

    /// <summary>
    /// Members keep their access across the interface boundary: an unmodified member is public in an interface and private
    /// elsewhere, so leaving an interface writes <c>public</c>. Entering one needs public members only (D-174).
    /// </summary>
    private static IEnumerable<TextChange> KeptAccess(TypeDeclarationSyntax part, TypeShape shape)
    {
        if (part is not InterfaceDeclarationSyntax || shape == TypeShape.Interface)
        {
            return [];
        }

        return part.Members
            .Where(m => !m.Modifiers.Any(t => t.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword))
            .Where(m => m is not (BasePropertyDeclarationSyntax { ExplicitInterfaceSpecifier: not null } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null }))
            .Where(m => !(m is ConstructorDeclarationSyntax ctor && ctor.Modifiers.Any(SyntaxKind.StaticKeyword)))
            .SelectMany(m => AccessHandlers.Changes(m, "public"));
    }

    private static bool HasAccessorAccess(MemberDecl member) =>
        member.Syntax is BasePropertyDeclarationSyntax { AccessorList: { } list } && list.Accessors.Any(a => a.Modifiers.Any(t => t.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword));

    private static string Words(Visibility visibility) => visibility switch
    {
        Visibility.ProtectedInternal => "protected internal",
        Visibility.PrivateProtected => "private protected",
        _ => visibility.ToString().ToLowerInvariant(),
    };

    private static IEnumerable<TextChange> Changes(TypeDeclarationSyntax part, TypeShape shape)
    {
        var isStruct = shape is TypeShape.Struct or TypeShape.RecordStruct;
        var dropped = new List<SyntaxKind> { SyntaxKind.AbstractKeyword, SyntaxKind.StaticKeyword };
        if (!isStruct)
        {
            dropped.Add(SyntaxKind.ReadOnlyKeyword);
        }

        if (shape != TypeShape.Struct)
        {
            dropped.Add(SyntaxKind.RefKeyword);
        }

        if (isStruct || shape is TypeShape.Interface or TypeShape.StaticClass or TypeShape.AbstractClass)
        {
            dropped.Add(SyntaxKind.SealedKeyword);
        }

        foreach (var modifier in part.Modifiers.Where(m => dropped.Contains(m.Kind())))
        {
            yield return new TextChange(TextSpan.FromBounds(modifier.SpanStart, modifier.FullSpan.End), "");
        }

        var added = shape switch
        {
            TypeShape.AbstractClass => "abstract ",
            TypeShape.StaticClass => "static ",
            _ => "",
        };
        var partial = part.Modifiers.FirstOrDefault(m => m.IsKind(SyntaxKind.PartialKeyword));
        var keyword = part.Keyword;
        var end = part is RecordDeclarationSyntax { ClassOrStructKeyword: var cs } && !cs.IsKind(SyntaxKind.None) ? cs.Span.End : keyword.Span.End;
        var text = shape switch
        {
            TypeShape.Interface => "interface",
            TypeShape.Struct => "struct",
            TypeShape.Record => "record",
            TypeShape.RecordStruct => "record struct",
            _ => "class",
        };
        if (partial.IsKind(SyntaxKind.None))
        {
            yield return new TextChange(TextSpan.FromBounds(keyword.SpanStart, end), added + text);
        }
        else
        {
            // `partial` stays right before the keyword.
            if (added.Length > 0)
            {
                yield return new TextChange(new TextSpan(partial.SpanStart, 0), added);
            }

            yield return new TextChange(TextSpan.FromBounds(keyword.SpanStart, end), text);
        }
    }
}
