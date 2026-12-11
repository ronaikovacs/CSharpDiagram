using System.Text.RegularExpressions;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// The ids a <c>renameMember</c> or <c>editMember</c> changes (diagram-contract 6.2 <c>renamed</c>, D-110): the member, its edges, its notes;
/// and those a <c>renameType</c> changes: every id that names the type (D-183).
/// </summary>
internal static class Renames
{
    public static IReadOnlyList<RenamedId>? Of(string text, string final, CanvasEdit edit, TextMetrics metrics, CancellationToken cancellationToken)
    {
        static IEnumerable<CanvasEdit> Flatten(CanvasEdit e) => e is BatchEdit b ? b.Edits.SelectMany(Flatten) : [e];
        var edits = Flatten(edit).OfType<EditMemberEdit>().ToList();
        var renames = Flatten(edit).OfType<RenameMemberEdit>().ToList();
        var renamed = Renamed(text, renames, metrics, cancellationToken) ?? [];
        var edited = edits.Count > 0 ? Edited(text, final, edits, [.. renamed.Select(r => r.To)], metrics, cancellationToken) ?? [] : [];
        var types = Flatten(edit).OfType<RenameTypeEdit>().ToList();
        var typeRenames = types.Count > 0 ? TypeRenames(text, final, types, metrics, cancellationToken) : [];
        var all = renamed.Concat(edited).Concat(typeRenames).ToList();
        return all.Count == 0 ? null : all;
    }

    /// <summary>
    /// Every id before the edit that is gone afterwards and, with the old type name replaced by the new one as a whole word, exists
    /// afterwards. Ids are built from the text, and the text changed exactly where the type is named.
    /// </summary>
    private static IReadOnlyList<RenamedId> TypeRenames(string text, string final, IReadOnlyList<RenameTypeEdit> renames, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var beforeModel = CsdParser.Parse(text, cancellationToken);
        var names = new List<(string From, string To)>();
        foreach (var rename in renames)
        {
            // Later renames in a batch name boxes by their ids at that point; the name before is enough for the word replacement.
            var id = names.Aggregate(rename.Box, (current, n) => Word(n.From).Replace(current, n.To));
            var from = beforeModel.Types.FirstOrDefault(t => t.Id == id || t.Id == rename.Box)?.Name;
            if (from is not null)
            {
                names.Add((from, rename.Name));
            }
        }

        var before = Ids(beforeModel, metrics, cancellationToken);
        var after = Ids(CsdParser.Parse(final, cancellationToken), metrics, cancellationToken);
        var result = new List<RenamedId>();
        foreach (var id in before.Where(id => !after.Contains(id)).Order(StringComparer.Ordinal))
        {
            var moved = names.Aggregate(id, (current, n) => Word(n.From).Replace(current, n.To));
            if (moved != id && after.Contains(moved))
            {
                result.Add(new RenamedId(id, moved));
            }
        }

        return result;
    }

    /// <summary>Ids of types, members (also hidden and collapsed ones), edges and notes.</summary>
    private static HashSet<string> Ids(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var diagram = DiagramBuilder.Build(model, metrics, cancellationToken).Model;
        var ids = model.Types.Select(t => t.Id).Concat(model.Types.SelectMany(t => t.Members).Select(m => m.Id)).ToHashSet(StringComparer.Ordinal);
        ids.UnionWith(diagram.Edges.Select(e => e.Id));
        ids.UnionWith(diagram.Notes.Select(n => n.Id));
        ids.UnionWith(diagram.Hidden.Select(h => h.Id));
        return ids;
    }

    private static Regex Word(string name) => new($@"(?<![A-Za-z0-9_]){Regex.Escape(name)}(?![A-Za-z0-9_])", RegexOptions.CultureInvariant);

    private static IReadOnlyList<RenamedId>? Renamed(string text, IReadOnlyList<RenameMemberEdit> renames, TextMetrics metrics, CancellationToken cancellationToken)
    {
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

    /// <summary>
    /// <c>editMember</c> may change the id through the kind, name or parameter types: the member's old id is paired with the one new id
    /// in its type; its edges and notes are paired when they exist before and after.
    /// </summary>
    private static IReadOnlyList<RenamedId>? Edited(string text, string final, IReadOnlyList<EditMemberEdit> edits, IReadOnlyList<string> renamedTo, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var beforeModel = CsdParser.Parse(text, cancellationToken);
        var afterModel = CsdParser.Parse(final, cancellationToken);
        var result = new List<RenamedId>();
        foreach (var typeId in edits.Select(e => e.Member[..e.Member.IndexOf("::", StringComparison.Ordinal)]).Distinct(StringComparer.Ordinal))
        {
            var before = beforeModel.FindType(typeId)?.Members.Select(m => m.Id).ToHashSet(StringComparer.Ordinal) ?? [];
            var after = afterModel.FindType(typeId)?.Members.Select(m => m.Id).ToHashSet(StringComparer.Ordinal) ?? [];
            var gone = edits.Select(e => e.Member).Where(id => id.StartsWith(typeId + "::", StringComparison.Ordinal) && !after.Contains(id)).ToList();
            var come = after.Where(id => !before.Contains(id) && !renamedTo.Contains(id)).ToList();
            if (gone.Count == 1 && come.Count == 1)
            {
                result.Add(new RenamedId(gone[0], come[0]));
            }
        }

        if (result.Count == 0)
        {
            return null;
        }

        var oldDiagram = DiagramBuilder.Build(beforeModel, metrics, cancellationToken).Model;
        var newDiagram = DiagramBuilder.Build(afterModel, metrics, cancellationToken).Model;
        foreach (var (from, to) in result.ToList())
        {
            foreach (var edge in oldDiagram.Edges.Where(e => e.Member == from))
            {
                var kind = edge.Id[..edge.Id.IndexOf(':', StringComparison.Ordinal)];
                if (newDiagram.Edges.FirstOrDefault(e => e.Member == to && e.Id.StartsWith(kind + ":", StringComparison.Ordinal)) is { } moved)
                {
                    result.Add(new RenamedId(edge.Id, moved.Id));
                }
            }

            result.AddRange(oldDiagram.Notes.Where(n => n.Owner == from).Select(n => new RenamedId(n.Id, $"note:{to}{n.Id[$"note:{from}".Length..]}"))
                .Where(r => newDiagram.Notes.Any(n => n.Id == r.To)));
        }

        return result;
    }
}
