namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>csd/skeleton</c> (diagram-contract 6.2, csd-syntax 6.3, T-0116).</summary>
/// <param name="Uri">The document's URI, for messages.</param>
/// <param name="Text">The <c>.csd</c> text.</param>
public sealed record SkeletonParams(string Uri, string Text);

/// <summary>Result of <c>csd/skeleton</c>.</summary>
/// <param name="Files">One file per top-level type; empty when the text has errors (D-199).</param>
/// <param name="Diagnostics">The text's errors when there are any; otherwise empty.</param>
public sealed record SkeletonResult(IReadOnlyList<GeneratedFile> Files, IReadOnlyList<Diagnostic> Diagnostics);

/// <summary>A generated C# file.</summary>
/// <param name="Path">Relative to the output folder, <c>/</c>-separated: <c>Shop/Orders/Order.cs</c>.</param>
/// <param name="Text">The file's text, <c>\n</c> line ends.</param>
public sealed record GeneratedFile(string Path, string Text);
