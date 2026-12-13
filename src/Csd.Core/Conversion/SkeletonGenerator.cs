using Csd.Core.Contracts;
using Csd.Core.Conversion.Internal;
using Csd.Core.Model;

namespace Csd.Core.Conversion;

/// <summary><c>.csd</c> → C# skeleton (csd-syntax 6.3, T-0116): one compilable file per top-level type.</summary>
public static class SkeletonGenerator
{
    /// <summary>The files for <paramref name="csdText"/>; none, and the errors, when the text has errors (D-199).</summary>
    /// <exception cref="OperationCanceledException">The request was cancelled.</exception>
    public static SkeletonResult Generate(string csdText, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csdText);
        var errors = CsdParser.Parse(csdText, cancellationToken).Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        return errors.Count > 0 ? new SkeletonResult([], errors) : new SkeletonResult(SkeletonWriter.Files(csdText, cancellationToken), []);
    }
}
