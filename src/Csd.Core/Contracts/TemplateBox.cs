namespace Csd.Core.Contracts;

/// <summary>The dashed box with the type parameters of a generic type (csd-syntax 3.7; diagram-contract 4.1).</summary>
/// <param name="Lines">One line per type parameter, with its constraints: "T : IEntity".</param>
/// <param name="Bounds">Position and size (absolute): over the top right corner of the type's box.</param>
public sealed record TemplateBox(IReadOnlyList<string> Lines, Rect Bounds);
