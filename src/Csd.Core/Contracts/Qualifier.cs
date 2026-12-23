namespace Csd.Core.Contracts;

/// <summary>The qualifier box of a qualified association (diagram-contract 4.2, csd-syntax 5.1).</summary>
/// <param name="Lines">One line per qualifier, <c>name : type</c>; they share the height of the box evenly.</param>
/// <param name="Bounds">Absolute bounds of the qualifier box.</param>
public sealed record Qualifier(IReadOnlyList<string> Lines, Rect Bounds);
