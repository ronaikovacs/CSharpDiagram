namespace Csd.Core.Contracts;

/// <summary>
/// Versions of the .csd file format (docs/csd-syntax.md) this build reads and writes.
/// </summary>
public static class FormatVersion
{
    /// <summary>The version written into new files.</summary>
    public const string Current = "0.2";

    /// <summary>All versions this build can read.</summary>
    public static IReadOnlyList<string> Supported { get; } = ["0.1", "0.2"];
}
