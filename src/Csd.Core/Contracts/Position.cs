namespace Csd.Core.Contracts;

/// <summary>A text position as in LSP (diagram-contract 3.1).</summary>
/// <param name="Line">0-based line.</param>
/// <param name="Character">0-based UTF-16 column.</param>
public sealed record Position(int Line, int Character);
