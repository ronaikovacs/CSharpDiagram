using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Conversion.Internal;

/// <summary>Names of declarations as in the element ids (diagram-contract 3.2).</summary>
internal static class Names
{
    /// <summary>The type's name with its generic arity, e.g. <c>Repository`1</c>.</summary>
    public static string Of(MemberDeclarationSyntax declaration)
    {
        var (identifier, parameters) = declaration switch
        {
            TypeDeclarationSyntax t => (t.Identifier.ValueText, t.TypeParameterList?.Parameters.Count ?? 0),
            BaseTypeDeclarationSyntax b => (b.Identifier.ValueText, 0),
            DelegateDeclarationSyntax d => (d.Identifier.ValueText, d.TypeParameterList?.Parameters.Count ?? 0),
            _ => throw new ArgumentException($"Not a type declaration: {declaration.Kind()}.", nameof(declaration)),
        };
        return parameters == 0 ? identifier : string.Create(CultureInfo.InvariantCulture, $"{identifier}`{parameters}");
    }

    public static bool IsPartial(MemberDeclarationSyntax declaration) => declaration.Modifiers.Any(SyntaxKind.PartialKeyword);

    /// <summary>A name without whitespace or trivia, e.g. <c>Shop.Orders</c>.</summary>
    public static string Clean(NameSyntax name) => string.Concat(name.ToString().Where(c => !char.IsWhiteSpace(c)));
}
