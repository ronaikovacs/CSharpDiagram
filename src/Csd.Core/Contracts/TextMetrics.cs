namespace Csd.Core.Contracts;

/// <summary>Font measurements the engine needs to size boxes; all diagram text uses one monospace font (diagram-contract 8).</summary>
/// <param name="FontFamily">CSS font-family, e.g. "Consolas, 'Cascadia Mono', monospace".</param>
/// <param name="FontSize">Font size in px at 100 % zoom.</param>
/// <param name="CharWidth">Width of one character, measured by the canvas.</param>
/// <param name="LineHeight">Height of one text line.</param>
/// <param name="Padding">Space inside a box, around the text.</param>
public sealed record TextMetrics(string FontFamily, double FontSize, double CharWidth, double LineHeight, double Padding)
{
    /// <summary>The defaults of diagram-contract 8, used by tests and by export without a canvas.</summary>
    public static TextMetrics Default { get; } = new("Consolas, 'Cascadia Mono', monospace", 11, 6.05, 16, 8);
}
