namespace Csd.Core.Contracts;

/// <summary>A C# source file sent by the host for conversion (diagram-contract 6.2, csd-syntax 6).</summary>
/// <param name="Path">The file's path or URI; used in messages only, the engine never reads it.</param>
/// <param name="Text">The file's full text.</param>
public sealed record SourceFile(string Path, string Text);
