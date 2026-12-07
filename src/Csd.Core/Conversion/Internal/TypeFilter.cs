using System.Text.RegularExpressions;

namespace Csd.Core.Conversion.Internal;

/// <summary>
/// <c>Include</c> / <c>Exclude</c> patterns (csd-syntax 4.2, 5.4): <c>Ns.*</c> matches every type in <c>Ns</c> and below,
/// <c>Ns.Type</c> matches that type and its nested types, <c>*</c> matches all. Generic arity is ignored.
/// </summary>
internal static partial class TypeFilter
{
    public static bool InScope(string id, IReadOnlyList<string> include, IReadOnlyList<string> exclude) =>
        include.Any(p => Matches(p, id)) && !exclude.Any(p => Matches(p, id));

    public static bool Matches(string pattern, string id)
    {
        var plain = Plain(id);
        pattern = pattern.Trim();
        if (pattern == "*")
        {
            return true;
        }

        return pattern.EndsWith(".*", StringComparison.Ordinal)
            ? plain.StartsWith(pattern[..^1], StringComparison.Ordinal)
            : plain == pattern || plain.StartsWith(pattern + ".", StringComparison.Ordinal);
    }

    /// <summary>The id without generic arity: <c>Shop.Repository`1</c> → <c>Shop.Repository</c>.</summary>
    public static string Plain(string id) => Arity().Replace(id, "");

    [GeneratedRegex("`[0-9]+")]
    private static partial Regex Arity();
}
