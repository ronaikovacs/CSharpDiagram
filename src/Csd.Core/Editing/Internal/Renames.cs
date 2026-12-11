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
    /// Pairs by structure, not by text: types by the renames applied in order (a type and its nested types move with it); members of
    /// each type in file order (a rename adds or removes none); edges by kind, ends and member; notes and hidden elements by owner.
    /// </summary>
    private static IReadOnlyList<RenamedId> TypeRenames(string text, string final, IReadOnlyList<RenameTypeEdit> renames, TextMetrics metrics, CancellationToken cancellationToken)
    {
        var beforeModel = CsdParser.Parse(text, cancellationToken);
        var afterModel = CsdParser.Parse(final, cancellationToken);

        // Original type id → id after all renames so far.
        var types = beforeModel.Types.ToDictionary(t => t.Id, t => t.Id, StringComparer.Ordinal);
        foreach (var rename in renames)
        {
            if (types.FirstOrDefault(p => p.Value == rename.Box).Key is not { } original)
            {
                continue;
            }

            var type = beforeModel.FindType(original)!;
            var arity = type.TypeParameters.Count == 0 ? "" : $"`{type.TypeParameters.Count}";
            var current = rename.Box;
            var container = current[..Math.Max(0, current.Length - type.Name.Length - arity.Length - 1)];
            var moved = (container.Length == 0 ? "" : container + ".") + rename.Name + arity;
            foreach (var key in types.Keys.ToList())
            {
                var id = types[key];
                types[key] = id == current ? moved : id.StartsWith(current + ".", StringComparison.Ordinal) ? moved + id[current.Length..] : id;
            }
        }

        var members = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var type in beforeModel.Types)
        {
            if (afterModel.FindType(types[type.Id]) is not { } after || after.Members.Count != type.Members.Count)
            {
                continue;
            }

            foreach (var (old, now) in type.Members.Zip(after.Members))
            {
                if (old.Kind == now.Kind && (old.Name == now.Name || old.Kind == MemberKind.Constructor))
                {
                    members[old.Id] = now.Id;
                }
            }
        }

        string Map(string id) => types.GetValueOrDefault(id) ?? members.GetValueOrDefault(id) ?? id;
        var result = types.Concat(members).Where(p => p.Key != p.Value).Select(p => new RenamedId(p.Key, p.Value)).ToList();

        var oldDiagram = DiagramBuilder.Build(beforeModel, metrics, cancellationToken).Model;
        var newDiagram = DiagramBuilder.Build(afterModel, metrics, cancellationToken).Model;
        foreach (var edge in oldDiagram.Edges)
        {
            var member = edge.Member is null ? null : Map(edge.Member);
            var matches = newDiagram.Edges.Where(e => e.Kind == edge.Kind && e.Source == Map(edge.Source) && e.Target == Map(edge.Target) && e.Member == member).ToList();
            if (matches.Count == 1 && matches[0].Id != edge.Id)
            {
                result.Add(new RenamedId(edge.Id, matches[0].Id));
            }
        }

        var noteIds = newDiagram.Notes.Select(n => n.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var note in oldDiagram.Notes.Where(n => Map(n.Owner) != n.Owner))
        {
            var moved = $"note:{Map(note.Owner)}{note.Id[$"note:{note.Owner}".Length..]}";
            if (noteIds.Contains(moved))
            {
                result.Add(new RenamedId(note.Id, moved));
            }
        }

        return [.. result.DistinctBy(r => r.From)];
    }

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
