using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Model.Internal;

/// <summary>Reads modifiers, kinds and type parameters from declarations.</summary>
internal static class Declarations
{
    public static TypeKind KindOf(MemberDeclarationSyntax declaration) => declaration switch
    {
        InterfaceDeclarationSyntax => TypeKind.Interface,
        StructDeclarationSyntax => TypeKind.Struct,
        RecordDeclarationSyntax record when record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => TypeKind.RecordStruct,
        RecordDeclarationSyntax => TypeKind.Record,
        EnumDeclarationSyntax => TypeKind.Enum,
        DelegateDeclarationSyntax => TypeKind.Delegate,
        _ => TypeKind.Class,
    };

    public static string NameOf(MemberDeclarationSyntax declaration) => declaration switch
    {
        BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
        DelegateDeclarationSyntax @delegate => @delegate.Identifier.ValueText,
        _ => throw new ArgumentException($"Not a type declaration: {declaration.Kind()}", nameof(declaration)),
    };

    public static TypeParameterListSyntax? TypeParametersOf(MemberDeclarationSyntax declaration) => declaration switch
    {
        TypeDeclarationSyntax type => type.TypeParameterList,
        DelegateDeclarationSyntax @delegate => @delegate.TypeParameterList,
        _ => null,
    };

    public static SyntaxList<TypeParameterConstraintClauseSyntax> ConstraintsOf(MemberDeclarationSyntax declaration) => declaration switch
    {
        TypeDeclarationSyntax type => type.ConstraintClauses,
        DelegateDeclarationSyntax @delegate => @delegate.ConstraintClauses,
        _ => default,
    };

    public static IReadOnlyList<TypeConstraint> Constraints(SyntaxList<TypeParameterConstraintClauseSyntax> clauses) =>
    [
        .. clauses
            .Select(c => new TypeConstraint(
                c.Name.Identifier.ValueText,
                [.. c.Constraints.OfType<TypeConstraintSyntax>().Select(t => TypeRefParser.Parse(t.Type))]))
            .Where(c => c.Types.Count > 0),
    ];

    /// <summary>The constraints of a clause as written, on one line with single spaces.</summary>
    public static string ConstraintText(TypeParameterConstraintClauseSyntax clause) =>
        string.Join(", ", clause.Constraints.Select(c => string.Join(' ', c.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));

    /// <summary>Accessibility written in the modifiers, or <see langword="null"/> when none is written.</summary>
    public static Visibility? VisibilityOf(SyntaxTokenList modifiers)
    {
        var isPublic = modifiers.Any(SyntaxKind.PublicKeyword);
        var isPrivate = modifiers.Any(SyntaxKind.PrivateKeyword);
        var isProtected = modifiers.Any(SyntaxKind.ProtectedKeyword);
        var isInternal = modifiers.Any(SyntaxKind.InternalKeyword);
        return (isPublic, isPrivate, isProtected, isInternal) switch
        {
            (true, _, _, _) => Visibility.Public,
            (_, true, true, _) => Visibility.PrivateProtected,
            (_, _, true, true) => Visibility.ProtectedInternal,
            (_, true, _, _) => Visibility.Private,
            (_, _, true, _) => Visibility.Protected,
            (_, _, _, true) => Visibility.Internal,
            _ => null,
        };
    }
}
