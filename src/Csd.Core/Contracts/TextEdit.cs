namespace Csd.Core.Contracts;

/// <summary>A change to the document text, as in LSP (diagram-contract 3.1).</summary>
/// <param name="Range">The text to replace; empty for an insertion.</param>
/// <param name="NewText">The replacement text; empty for a deletion.</param>
public sealed record TextEdit(Range Range, string NewText);
