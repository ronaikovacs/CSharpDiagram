namespace Csd.Core.Contracts;

/// <summary>Horizontal text alignment at a point, as SVG <c>text-anchor</c> (diagram-contract 4.2).</summary>
public enum TextAnchor
{
    /// <summary>Text starts at the point.</summary>
    Start,

    /// <summary>Text is centred on the point.</summary>
    Middle,

    /// <summary>Text ends at the point.</summary>
    End,
}
