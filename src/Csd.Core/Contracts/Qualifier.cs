namespace Csd.Core.Contracts;

/// <summary>The qualifier box of a qualified association (diagram-contract 4.2, csd-syntax 5.1).</summary>
/// <param name="Text">The qualifier text.</param>
/// <param name="Bounds">Absolute bounds of the qualifier box.</param>
public sealed record Qualifier(string Text, Rect Bounds);
