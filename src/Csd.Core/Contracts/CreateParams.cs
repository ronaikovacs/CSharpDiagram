namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>csd/create</c> (diagram-contract 6.2).</summary>
/// <param name="Sources">The C# files to convert.</param>
public sealed record CreateParams(IReadOnlyList<SourceFile> Sources);
