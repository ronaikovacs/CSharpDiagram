using Csd.Core.Contracts;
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

        var source = c.Model.Tree.GetText();
        var changes = parts.SelectMany(p => Changes(p, edit.Shape).Concat(KeptAccess(p, edit.Shape))).OrderBy(t => t.Span.Start).ToList();
        return source.WithChanges(changes).ToString();
    }

    /// <summary>
    /// Members keep their access across the interface boundary (an unmodified member is public in an interface, private
    /// elsewhere): leaving an interface writes <c>public</c>, entering one writes <c>private</c>.
    /// </summary>
    private static IEnumerable<TextChange> KeptAccess(TypeDeclarationSyntax part, TypeShape shape)
    {
        var wasInterface = part is InterfaceDeclarationSyntax;
        if (wasInterface == (shape == TypeShape.Interface))
        {
            return [];
        }

        var keyword = wasInterface ? "public" : "private";
        return part.Members
            .Where(m => !m.Modifiers.Any(t => t.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword))
            .Where(m => m is not (BasePropertyDeclarationSyntax { ExplicitInterfaceSpecifier: not null } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null }))
            .Where(m => !(m is ConstructorDeclarationSyntax ctor && ctor.Modifiers.Any(SyntaxKind.StaticKeyword)))
            .SelectMany(m => AccessHandlers.Changes(m, keyword));
    }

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
