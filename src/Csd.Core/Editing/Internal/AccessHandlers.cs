using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Editing.Internal;

/// <summary><c>setAccess</c> (diagram-contract 5.2, D-107): rewrites the C# access modifiers, keeping every other modifier in place.</summary>
internal static class AccessHandlers
{
    private static readonly SyntaxKind[] AccessKinds = [SyntaxKind.PublicKeyword, SyntaxKind.PrivateKeyword, SyntaxKind.ProtectedKeyword, SyntaxKind.InternalKeyword, SyntaxKind.FileKeyword];

    public static string SetAccess(SetAccessEdit edit, EditContext c)
    {
        var keyword = edit.Access switch
        {
            Access.Public => "public",
            Access.Private => "private",
            Access.Protected => "protected",
            Access.Internal => "internal",
            _ => throw EditFailure.Invalid("Only public, private, protected and internal can be set from the diagram."),
        };
        var (_, type, member) = Elements.Find(c, edit.Element);
        IEnumerable<MemberDeclarationSyntax> declarations = member is null ? Check(c, type, edit.Access) : [Check(type, member, edit.Access)];
        var source = c.Model.Tree.GetText();
        var changes = declarations.SelectMany(d => Changes(d, keyword)).OrderBy(t => t.Span.Start).ToList();
        return source.WithChanges(changes).ToString();
    }

    private static IReadOnlyList<MemberDeclarationSyntax> Check(EditContext c, TypeDecl type, Access access)
    {
        if (type.ContainingTypeId is null && access is Access.Private or Access.Protected)
        {
            throw EditFailure.Invalid("A top-level type can only be public or internal.");
        }

        var container = type.ContainingTypeId is null ? null : c.Model.FindType(type.ContainingTypeId);
        if (container is not null)
        {
            CheckContainer(container, access);
        }

        return type.Parts;
    }

    private static MemberDeclarationSyntax Check(TypeDecl type, MemberDecl member, Access access)
    {
        if (member.IsSynthesized || member.Kind is MemberKind.EnumLiteral or MemberKind.Operator or MemberKind.ConversionOperator)
        {
            throw EditFailure.Invalid($"The access of '{member.Name}' cannot be changed.");
        }

        if (type.Kind == TypeKind.Interface)
        {
            throw EditFailure.Invalid("Interface members keep their access.");
        }

        var declaration = member.Syntax?.AncestorsAndSelf().OfType<MemberDeclarationSyntax>().FirstOrDefault()
            ?? throw EditFailure.Invalid($"'{member.Name}' has no declaration to change.");
        if (declaration is BasePropertyDeclarationSyntax { ExplicitInterfaceSpecifier: not null } or MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null }
            || (declaration is ConstructorDeclarationSyntax ctor && ctor.Modifiers.Any(SyntaxKind.StaticKeyword)))
        {
            throw EditFailure.Invalid($"The access of '{member.Name}' cannot be changed.");
        }

        CheckModifiers(declaration, member.Name, access);
        CheckContainer(type, access);
        return declaration;
    }

    /// <summary>Access C# rejects because of the member's other modifiers or its accessors (CS0621, CS0507, CS0273, CS8799).</summary>
    private static void CheckModifiers(MemberDeclarationSyntax declaration, string name, Access access)
    {
        var modifiers = declaration.Modifiers;
        if (modifiers.Any(SyntaxKind.OverrideKeyword) || modifiers.Any(SyntaxKind.PartialKeyword))
        {
            throw EditFailure.Invalid($"The access of '{name}' follows its base or other part; change it there.");
        }

        if (access == Access.Private && (modifiers.Any(SyntaxKind.AbstractKeyword) || modifiers.Any(SyntaxKind.VirtualKeyword)))
        {
            throw EditFailure.Invalid($"'{name}' is abstract or virtual and cannot be private.");
        }

        var accessors = declaration is BasePropertyDeclarationSyntax { AccessorList: { } list } ? list.Accessors : default;
        var restricted = accessors.SelectMany(a => a.Modifiers).Where(m => AccessKinds.Contains(m.Kind())).Select(m => m.Kind()).ToList();
        var widerThanPrivate = restricted.All(k => k == SyntaxKind.PrivateKeyword) || (restricted.Count == 2 && restricted.Contains(SyntaxKind.PrivateKeyword));
        if (restricted.Count > 0 && access != Access.Public && (access == Access.Private || !widerThanPrivate))
        {
            throw EditFailure.Invalid($"An accessor of '{name}' has its own access; the property must stay wider than it.");
        }
    }

    private static void CheckContainer(TypeDecl container, Access access)
    {
        if (access == Access.Protected && (container.Kind is TypeKind.Struct or TypeKind.RecordStruct || container.IsStatic))
        {
            throw EditFailure.Invalid("Protected is not allowed in a struct or a static class.");
        }
    }

    /// <summary>The first access keyword becomes the new one, the others go with their trailing spaces; none written: inserted first.</summary>
    internal static IEnumerable<TextChange> Changes(MemberDeclarationSyntax declaration, string keyword)
    {
        var written = declaration.Modifiers.Where(m => AccessKinds.Contains(m.Kind())).ToList();
        if (written.Count == 0)
        {
            var first = declaration.Modifiers.Count > 0
                ? declaration.Modifiers[0]
                : declaration.DescendantTokens().First(t => !t.Parent!.AncestorsAndSelf().OfType<AttributeListSyntax>().Any());
            yield return new TextChange(new TextSpan(first.SpanStart, 0), $"{keyword} ");
            yield break;
        }

        yield return new TextChange(written[0].Span, keyword);
        foreach (var extra in written.Skip(1))
        {
            yield return new TextChange(TextSpan.FromBounds(extra.SpanStart, extra.FullSpan.End), "");
        }
    }
}
