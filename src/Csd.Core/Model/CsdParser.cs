using Csd.Core.Model.Internal;

namespace Csd.Core.Model;

/// <summary>Reads <c>.csd</c> text into a <see cref="CsdModel"/> (csd-syntax 2–4).</summary>
public static class CsdParser
{
    /// <summary>
    /// Parses <paramref name="text"/> with the latest C# language version. Never throws for bad input: problems
    /// become diagnostics in <see cref="CsdModel.Diagnostics"/>.
    /// </summary>
    /// <exception cref="OperationCanceledException">When <paramref name="cancellationToken"/> is cancelled.</exception>
    public static CsdModel Parse(string text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        // A cached result must not hide a cancelled request.
        cancellationToken.ThrowIfCancellationRequested();
        return ParseCache.GetOrParse(text, t => ModelBuilder.Build(t, cancellationToken));
    }
}
