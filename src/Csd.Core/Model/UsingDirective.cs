namespace Csd.Core.Model;

/// <summary>A using directive; Diagram resolves type names with these (csd-syntax 4.4).</summary>
/// <param name="Name">The namespace or type as written, whitespace normalized.</param>
/// <param name="Alias">The alias of <c>using A = …;</c>, or null.</param>
/// <param name="IsStatic">True for <c>using static</c>.</param>
/// <param name="IsGlobal">True for <c>global using</c>.</param>
/// <param name="Namespace">The enclosing namespace; empty at file level.</param>
public sealed record UsingDirective(string Name, string? Alias, bool IsStatic, bool IsGlobal, string Namespace);
