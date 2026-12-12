using System.Runtime.CompilerServices;
using Csd.Core.Contracts;
using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// The diagrams built for a model, per text metrics (T-0104, D-190). Entries live as long as their model (the parse cache keeps
/// the last few); building is deterministic, so a cached result equals a new one.
/// </summary>
internal static class BuildCache
{
    private static readonly ConditionalWeakTable<CsdModel, List<(TextMetrics Metrics, DiagramResult Result)>> Built = [];

    public static DiagramResult GetOrBuild(CsdModel model, TextMetrics metrics, Func<DiagramResult> build)
    {
        var entries = Built.GetOrCreateValue(model);
        lock (entries)
        {
            foreach (var (m, result) in entries)
            {
                if (m == metrics)
                {
                    return result;
                }
            }
        }

        var built = build();
        lock (entries)
        {
            entries.Add((metrics, built));
        }

        return built;
    }
}
