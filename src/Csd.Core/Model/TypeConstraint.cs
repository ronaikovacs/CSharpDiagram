namespace Csd.Core.Model;

/// <summary>Type constraints of one type parameter; <c>class</c>, <c>struct</c>, <c>new()</c> and similar are left out.</summary>
/// <param name="TypeParameter">The constrained type parameter.</param>
/// <param name="Types">The constraint types, e.g. <c>IEntity</c> in <c>where T : IEntity</c>.</param>
public sealed record TypeConstraint(string TypeParameter, IReadOnlyList<TypeRef> Types);
