using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Conversion.Internal;

/// <summary>Diagnostics of the conversion (codes CSD0200-0299). Source problems have an empty range and name the file.</summary>
internal static class ConversionDiagnostics
{
    private static readonly Range None = new(new Position(0, 0), new Position(0, 0));

    public static Diagnostic SyntaxErrors(string path) =>
        new(None, DiagnosticSeverity.Warning, "CSD0200", $"{path} has syntax errors; its types are read as far as possible.");

    public static Diagnostic Duplicate(string path, string id) =>
        new(None, DiagnosticSeverity.Warning, "CSD0201", $"{path}: '{id}' is declared again without 'partial'; the first declaration is used.");

    public static Diagnostic NoTypes() =>
        new(None, DiagnosticSeverity.Info, "CSD0202", "No C# types were found in the selected files.");

    public static Diagnostic NothingToAdd() =>
        new(None, DiagnosticSeverity.Info, "CSD0203", "All types of the selected files are already in the diagram.");

    public static Diagnostic KeptForFileAttributes(string id) =>
        new(None, DiagnosticSeverity.Warning, "CSD0205", $"'{id}' is no longer in the code but was kept: it carries the file's [diagram: ...] attributes. Move them, then remove the type by hand.");

    public static Diagnostic UpToDate() =>
        new(None, DiagnosticSeverity.Info, "CSD0204", "The diagram is already up to date with the code.");
}
