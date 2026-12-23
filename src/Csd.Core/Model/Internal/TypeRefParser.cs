using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model.Internal;

/// <summary>Turns Roslyn type syntax into a <see cref="TypeRef"/>.</summary>
/// <remarks>Known limit: for <c>Outer&lt;int&gt;.Inner&lt;string&gt;</c> the left side stays in <see cref="TypeRef.Name"/> as written; only the right side's arguments are parsed.</remarks>
internal static class TypeRefParser
{
    public static TypeRef Parse(TypeSyntax type)
    {
        var text = Text.Normalize(type.ToString());
        return type switch
        {
            NullableTypeSyntax nullable => Parse(nullable.ElementType) with { IsNullable = true, Text = text },
            ArrayTypeSyntax array => ParseArray(array, text),
            TupleTypeSyntax tuple => new TypeRef("(,)", [.. tuple.Elements.Select(e => Parse(e.Type))], false, 0, text)
            {
                ElementNames = [.. tuple.Elements.Select(e => e.Identifier.IsKind(SyntaxKind.None) ? null : e.Identifier.ValueText)],
            },
            PointerTypeSyntax pointer => new TypeRef("*", [Parse(pointer.ElementType)], false, 0, text),
            GenericNameSyntax generic => new TypeRef(generic.Identifier.ValueText, Arguments(generic), false, 0, text),
            QualifiedNameSyntax { Right: GenericNameSyntax right } qualified =>
                new TypeRef($"{Text.Normalize(qualified.Left.ToString())}.{right.Identifier.ValueText}", Arguments(right), false, 0, text),
            AliasQualifiedNameSyntax { Name: GenericNameSyntax right } alias =>
                new TypeRef($"{alias.Alias.Identifier.ValueText}::{right.Identifier.ValueText}", Arguments(right), false, 0, text),
            _ => new TypeRef(text, [], false, 0, text),
        };
    }

    private static TypeRef ParseArray(ArrayTypeSyntax array, string text)
    {
        // int[][,] is an array (rank 1) of arrays (rank 2) of int: the first rank specifier is the outermost.
        TypeRef element = Parse(array.ElementType);
        for (var i = array.RankSpecifiers.Count - 1; i >= 1; i--)
        {
            var rank = array.RankSpecifiers[i].Rank;
            element = new TypeRef("[]", [element], false, rank, $"{element.Text}[{new string(',', rank - 1)}]");
        }

        return new TypeRef("[]", [element], false, array.RankSpecifiers[0].Rank, text);
    }

    private static TypeRef[] Arguments(GenericNameSyntax generic) =>
        [.. generic.TypeArgumentList.Arguments.Select(Parse)];
}
