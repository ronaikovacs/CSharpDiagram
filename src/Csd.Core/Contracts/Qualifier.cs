namespace Csd.Core.Contracts;

/// <summary>The qualifier box of a qualified association (diagram-contract 4.2, csd-syntax 5.1).</summary>
/// <param name="Lines">One line per qualifier, <c>name : type</c>; they share the height of the box evenly.</param>
/// <param name="Bounds">Absolute bounds of the qualifier box.</param>
/// <param name="Parts">The qualifier of each line.</param>
public sealed record Qualifier(IReadOnlyList<string> Lines, Rect Bounds, IReadOnlyList<QualifierPart> Parts);

/// <summary>One qualifier, as the association popup shows and edits it (<c>setQualifier</c>).</summary>
/// <param name="Type">The C# type as written.</param>
/// <param name="Name">The name from the tuple or the <c>Qualifier</c> attribute; absent when a default name is shown.</param>
public sealed record QualifierPart(string Type, string? Name = null);
