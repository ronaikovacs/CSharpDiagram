namespace Csd.Core.Contracts;

/// <summary>A text range as in LSP; the end is exclusive (diagram-contract 3.1).</summary>
/// <remarks>Outside this namespace, use <c>using Range = Csd.Core.Contracts.Range;</c> to avoid the clash with <see cref="System.Range"/>.</remarks>
/// <param name="Start">First position of the range.</param>
/// <param name="End">Position after the last character of the range.</param>
public sealed record Range(Position Start, Position End);
