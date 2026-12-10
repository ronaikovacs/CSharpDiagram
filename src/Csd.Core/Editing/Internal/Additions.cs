using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Editing.Internal;

/// <summary>The ids <c>addMember</c> creates (diagram-contract 6.2 <c>added</c>, D-156): the new members and their edges.</summary>
internal static class Additions
{
    public static IReadOnlyList<string>? Of(string before, string after, CanvasEdit edit, IReadOnlyList<RenamedId>? renamed, TextMetrics metrics, CancellationToken cancellationToken)
    {
        static IEnumerable<CanvasEdit> Flatten(CanvasEdit e) => e is BatchEdit b ? b.Edits.SelectMany(Flatten) : [e];
        if (!Flatten(edit).OfType<AddMemberEdit>().Any())
        {
            return null;
        }

        static HashSet<string> Members(CsdModel model) =>
            model.Types.SelectMany(t => t.Members).Where(m => !m.IsSynthesized).Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
        var parsed = CsdParser.Parse(after, cancellationToken);
        var added = Members(parsed);
        added.ExceptWith(Members(CsdParser.Parse(before, cancellationToken)));
        added.ExceptWith(renamed?.Select(r => r.To) ?? []);
        if (added.Count == 0)
        {
            return null;
        }

        var edges = DiagramBuilder.Build(parsed, metrics, cancellationToken).Model.Edges.Where(e => e.Member is { } m && added.Contains(m)).Select(e => e.Id);
        return [.. added.Order(StringComparer.Ordinal), .. edges];
    }
}
