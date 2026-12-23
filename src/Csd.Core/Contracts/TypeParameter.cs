namespace Csd.Core.Contracts;

/// <summary>A type parameter of a generic type (diagram-contract 4.1).</summary>
/// <param name="Name">Its name, e.g. "T".</param>
/// <param name="Constraints">Its constraints as written, e.g. "class, IEntity, new()"; absent when it has none.</param>
public sealed record TypeParameter(string Name, string? Constraints = null);
