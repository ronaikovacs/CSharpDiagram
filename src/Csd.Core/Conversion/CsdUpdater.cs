using Csd.Core.Contracts;
using Csd.Core.Conversion.Internal;
using Csd.Core.Model;

namespace Csd.Core.Conversion;

/// <summary>Brings types from C# code into an existing <c>.csd</c> (csd-syntax 6.2).</summary>
public static class CsdUpdater
{
    /// <summary>
    /// Adds every type of <paramref name="sources"/> that the diagram does not have yet, without layout attributes, and the
    /// usings they need. When the file has <c>Include</c> patterns, types outside them get an <c>Include</c> (D-72).
    /// Types already in the diagram are not changed.
    /// </summary>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    /// <param name="csdText">The <c>.csd</c> text.</param>
    /// <param name="sources">The C# files.</param>
    /// <param name="types">Only these types (simple names or ids; T-0112), or null for all.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public static ConversionOutcome AddTypes(string csdText, IReadOnlyList<SourceFile> sources, IReadOnlyList<string>? types = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csdText);
        ArgumentNullException.ThrowIfNull(sources);
        var csd = CsdParser.Parse(csdText, cancellationToken);
        if (IsUnreadable(csd))
        {
            return new ConversionOutcome([], [], Unreadable: true);
        }

        var code = CodeReader.Read(sources, cancellationToken);
        var ids = csd.Types.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        var added = code.Types.Where(t => !ids.Contains(t.Id) && (types is null || types.Any(name => Named(t, name)))).ToList();
        var diagnostics = code.Diagnostics.ToList();
        if (added.Count == 0)
        {
            diagnostics.Add(code.Types.Count == 0 ? ConversionDiagnostics.NoTypes() : ConversionDiagnostics.NothingToAdd());
            return new ConversionOutcome([], diagnostics);
        }

        var text = Placement.AddUsings(Placement.AddTypes(csdText, added), code.Usings);
        if (csd.File.Include.Count > 0)
        {
            var patterns = added.Where(t => !TypeFilter.InScope(t.Id, csd.File.Include, csd.File.Exclude)).Select(t => TypeFilter.Plain(t.Id)).ToList();
            var include = CsdParser.Parse(text, cancellationToken).File.Attributes.OfType<DiagramAttribute.Include>().Last();
            text = Placement.AddIncludes(text, include.Syntax, patterns);
        }

        return new ConversionOutcome(TextDiff.Edits(csdText, text), diagnostics);
    }

    /// <summary>True if <paramref name="name"/> is the type's id or its simple name (T-0112).</summary>
    private static bool Named(CodeType type, string name)
    {
        var simple = type.Id[(type.Id.LastIndexOfAny(['.', '+']) + 1)..];
        var tick = simple.IndexOf('`', StringComparison.Ordinal);
        return type.Id == name || (tick < 0 ? simple : simple[..tick]) == name;
    }

    /// <summary>
    /// Updates the diagram from code: matched types and members (by id) take their declaration from the code and keep their
    /// attribute lists; new ones are added, removed ones dropped with their attributes and the edges to them (D-71, D-74).
    /// </summary>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    public static ConversionOutcome Update(string csdText, IReadOnlyList<SourceFile> sources, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csdText);
        ArgumentNullException.ThrowIfNull(sources);
        var csd = CsdParser.Parse(csdText, cancellationToken);
        if (IsUnreadable(csd))
        {
            return new ConversionOutcome([], [], Unreadable: true);
        }

        var code = CodeReader.Read(sources, cancellationToken);
        var (merged, added, kept) = Merger.Update(csdText, csd, code);
        var text = Placement.AddTypes(merged, added);
        if (added.Count > 0 || text != csdText)
        {
            text = Placement.AddUsings(text, code.Usings);
        }

        var edits = TextDiff.Edits(csdText, text);
        var diagnostics = code.Diagnostics.Concat(kept).ToList();
        if (edits.Count == 0)
        {
            diagnostics.Add(ConversionDiagnostics.UpToDate());
        }

        return new ConversionOutcome(edits, diagnostics);
    }

    private static bool IsUnreadable(CsdModel csd) =>
        csd.Types.Count == 0 && csd.Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
