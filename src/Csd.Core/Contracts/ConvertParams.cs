namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>csd/addTypes</c> and <c>csd/update</c> (diagram-contract 6.2).</summary>
/// <param name="Uri">The <c>.csd</c> document's URI.</param>
/// <param name="DocumentVersion">The document version the text belongs to.</param>
/// <param name="Text">The full <c>.csd</c> text.</param>
/// <param name="Sources">The C# files to take types from.</param>
public sealed record ConvertParams(string Uri, int DocumentVersion, string Text, IReadOnlyList<SourceFile> Sources);
