using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Editing.Internal;

/// <summary>The ids a <c>renameMember</c> changes (diagram-contract 6.2 <c>renamed</c>, D-110): the member, its edges, its notes.</summary>
internal static class Renames
{
    public static IReadOnlyList<RenamedId>? Of(string text, CanvasEdit edit, TextMetrics metrics, CancellationToken cancellationToken)
    {
        static IEnumerable<CanvasEdit> Flatten(CanvasEdit e) => e is BatchEdit b ? b.Edits.SelectMany(Flatten) : [e];
        var renames = Flatten(edit).OfType<RenameMemberEdit>().ToList();
        if (renames.Count == 0)
        {
            return null;
        }

        var model = DiagramBuilder.Build(CsdParser.Parse(text), metrics, cancellationToken).Model;
        var result = new List<RenamedId>();
        foreach (var rename in renames)
        {
            var from = rename.Member;
            var to = $"{from[..(from.IndexOf("::", StringComparison.Ordinal) + 2)]}{rename.Name}";
            if (from == to)
            {
                continue;
            }

            result.Add(new RenamedId(from, to));
            if (model is null)
            {
                continue;
            }

            result.AddRange(model.Edges.Where(e => e.Member == from && e.Id.EndsWith(from, StringComparison.Ordinal)).Select(e => new RenamedId(e.Id, e.Id[..^from.Length] + to)));
            result.AddRange(model.Notes.Where(n => n.Owner == from).Select(n => new RenamedId(n.Id, $"note:{to}{n.Id[$"note:{from}".Length..]}")));
        }

        return result.Count == 0 ? null : result;
    }
}
