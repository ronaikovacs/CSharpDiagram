namespace Csd.Core.Contracts;

/// <summary>Export formats (diagram-contract 6.2).</summary>
public enum ExportFormat
{
    /// <summary>A standalone SVG file.</summary>
    Svg,

    /// <summary>A Mermaid <c>classDiagram</c> (T-0114); layout is lost.</summary>
    Mermaid,
}
