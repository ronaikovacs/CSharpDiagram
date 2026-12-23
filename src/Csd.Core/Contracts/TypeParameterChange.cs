namespace Csd.Core.Contracts;

/// <summary>A type parameter as <c>setTypeParameters</c> wants it (diagram-contract 5.1).</summary>
/// <param name="Name">Its name, new or unchanged.</param>
/// <param name="From">The current name of an existing type parameter; absent: a new one.</param>
/// <param name="Constraints">All its constraints, "class, IEntity, new()"; absent or empty: none.</param>
public sealed record TypeParameterChange(string Name, string? From = null, string? Constraints = null);
