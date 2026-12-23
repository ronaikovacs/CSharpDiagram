namespace Csd.Core.Model;

/// <summary>A type as written in the text, split into its parts; Diagram unwraps and resolves it (csd-syntax 5.1, 4.4).</summary>
/// <param name="Name">
/// The name without type arguments as written, e.g. <c>List</c>, <c>Shop.Data.IRepository</c>, <c>int</c>.
/// Special names: <c>[]</c> for arrays, <c>(,)</c> for tuples and <c>*</c> for pointers, with the element types in <paramref name="Arguments"/>.
/// </param>
/// <param name="Arguments">Type arguments, the array element type, or the tuple element types.</param>
/// <param name="IsNullable">True for <c>T?</c>.</param>
/// <param name="ArrayRank">For arrays, the number of dimensions (<c>int[,]</c> is 2); otherwise 0.</param>
/// <param name="Text">The whole type as written, whitespace normalized, e.g. <c>Dictionary&lt;string,List&lt;OrderLine&gt;&gt;</c>.</param>
public sealed record TypeRef(string Name, IReadOnlyList<TypeRef> Arguments, bool IsNullable, int ArrayRank, string Text)
{
    /// <summary>For tuples, the element names as written, in the order of <see cref="Arguments"/>; null for an element without a name. Otherwise empty.</summary>
    public IReadOnlyList<string?> ElementNames { get; init; } = [];

    /// <summary>True for an array type.</summary>
    public bool IsArray => ArrayRank > 0;
}
