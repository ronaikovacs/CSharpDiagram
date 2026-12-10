using Csd.Core.Model;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// Removes base-list entries of one type (diagram-contract 5.2 <c>removeBaseType</c>, D-177): on every partial part, with
/// base-constructor arguments; an emptied list loses its <c>:</c>. Type-level <c>From</c> / <c>To</c> / <c>Draw</c> for a
/// removed target go too.
/// </summary>
internal static class BaseLists
{
    /// <summary>
    /// The text without the entries of <paramref name="typeId"/>'s base lists that <paramref name="match"/> accepts. The same
    /// test picks the type-level edge attributes to remove by their target.
    /// </summary>
    public static string Remove(string text, string typeId, Func<TypeRef, TypeDecl, TypeResolver, bool> match)
    {
        var model = CsdParser.Parse(text);
        var type = model.FindType(typeId) ?? throw EditFailure.Invalid($"Unknown type '{typeId}'.");
        var resolver = new TypeResolver(model);
        var references = type.BaseTypes.GroupBy(b => Plain(b.Text), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        bool Removed(BaseTypeSyntax entry) => references.TryGetValue(Plain(entry.Type.ToString()), out var reference) && match(reference, type, resolver);

        var changes = type.Parts.OfType<TypeDeclarationSyntax>()
            .Where(p => p.BaseList is not null)
            .SelectMany(p => Changes(p.BaseList!, Removed))
            .ToList();
        if (changes.Count > 0)
        {
            text = model.Tree.GetText().WithChanges(changes).ToString();
        }

        bool Routed(A attribute) => attribute switch
        {
            A.From { Target: { } t } => match(t, type, resolver),
            A.To { Target: { } t } => match(t, type, resolver),
            A.Draw { Target: { } t } => match(t, type, resolver),
            _ => false,
        };
        return AttributeWriter.RemoveAll(text, new Owner.Type(typeId), Routed);
    }

    /// <summary>One change per run of removed entries, so separators and line breaks between kept entries stay as written.</summary>
    private static IEnumerable<TextChange> Changes(BaseListSyntax list, Func<BaseTypeSyntax, bool> removed)
    {
        var types = list.Types;
        var gone = types.Select(removed).ToList();
        if (!gone.Contains(true))
        {
            yield break;
        }

        if (!gone.Contains(false))
        {
            // The whole list, with its ':' and the space before it; constraints after it stay.
            yield return new TextChange(TextSpan.FromBounds(list.ColonToken.GetPreviousToken().Span.End, list.Span.End), "");
            yield break;
        }

        for (var i = 0; i < types.Count; i++)
        {
            if (!gone[i])
            {
                continue;
            }

            var last = i;
            while (last + 1 < types.Count && gone[last + 1])
            {
                last++;
            }

            // After a kept entry: from its end (", X"); at the start: up to the next kept entry ("X, ").
            yield return i > 0
                ? new TextChange(TextSpan.FromBounds(types[i - 1].Span.End, types[last].Span.End), "")
                : new TextChange(TextSpan.FromBounds(types[i].SpanStart, types[last + 1].SpanStart), "");
            i = last;
        }
    }

    private static string Plain(string text) => string.Concat(text.Where(ch => !char.IsWhiteSpace(ch)));
}
