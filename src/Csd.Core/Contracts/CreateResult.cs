namespace Csd.Core.Contracts;

/// <summary>Result of <c>csd/create</c> (diagram-contract 6.2).</summary>
/// <param name="Text">The text of the new <c>.csd</c> file.</param>
/// <param name="Diagnostics">Problems in the sources (warnings) and notes such as "no types found" (information).</param>
public sealed record CreateResult(string Text, IReadOnlyList<Diagnostic> Diagnostics);
