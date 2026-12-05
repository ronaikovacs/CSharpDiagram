namespace Csd.Core.Contracts;

/// <summary>Result of <c>diagram/export</c> (diagram-contract 6.2).</summary>
/// <param name="Content">The exported file content.</param>
public sealed record ExportResult(string Content);
