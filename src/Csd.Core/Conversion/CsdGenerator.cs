using Csd.Core.Contracts;
using Csd.Core.Conversion.Internal;

namespace Csd.Core.Conversion;

/// <summary>Creates a <c>.csd</c> from C# code (csd-syntax 6.1, D-75, D-76).</summary>
public static class CsdGenerator
{
    /// <summary>
    /// Reads <paramref name="sources"/>, merges partial types, removes bodies, initializers and real attributes, expands
    /// records and primary constructors, and writes a new <c>.csd</c> with <c>using Csd;</c>, <c>Version</c> and
    /// <c>Include</c>, without layout attributes.
    /// </summary>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    public static CreateResult Create(IReadOnlyList<SourceFile> sources, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var code = CodeReader.Read(sources, cancellationToken);
        var diagnostics = code.Diagnostics.ToList();
        if (code.Types.Count == 0)
        {
            diagnostics.Add(ConversionDiagnostics.NoTypes());
        }

        return new CreateResult(CsdWriter.WriteFile(code), diagnostics);
    }
}
