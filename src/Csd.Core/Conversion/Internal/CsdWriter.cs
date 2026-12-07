using System.Text;
using Csd.Core.Contracts;

namespace Csd.Core.Conversion.Internal;

/// <summary>Writes a new <c>.csd</c> file from the code (csd-syntax 6.1 step 5, D-75).</summary>
internal static class CsdWriter
{
    public static string WriteFile(CodeModel code)
    {
        var sb = new StringBuilder();
        foreach (var directive in Usings(code.Usings))
        {
            sb.Append(directive).Append('\n');
        }

        sb.Append('\n').Append("[diagram: Version(\"").Append(FormatVersion.Current).Append("\")");
        var patterns = IncludePatterns(code.Types);
        if (patterns.Count > 0)
        {
            sb.Append(", Include(").AppendJoin(", ", patterns.Select(p => $"\"{p}\"")).Append(')');
        }

        sb.Append("]\n");
        var global = code.Types.Where(t => t.Namespace.Length == 0).ToList();
        var namespaces = code.Types.Where(t => t.Namespace.Length > 0).Select(t => t.Namespace).Distinct(StringComparer.Ordinal).ToList();
        foreach (var type in global)
        {
            sb.Append('\n').Append(TypeWriter.Write(type.Parts));
        }

        if (namespaces.Count == 1 && global.Count == 0)
        {
            sb.Append("\nnamespace ").Append(namespaces[0]).Append(";\n");
            foreach (var type in code.Types)
            {
                sb.Append('\n').Append(TypeWriter.Write(type.Parts));
            }

            return sb.ToString();
        }

        foreach (var ns in namespaces)
        {
            sb.Append("\nnamespace ").Append(ns).Append("\n{\n");
            var types = code.Types.Where(t => t.Namespace == ns).ToList();
            for (var i = 0; i < types.Count; i++)
            {
                sb.Append(i > 0 ? "\n" : "").Append(TypeWriter.Write(types[i].Parts, "    "));
            }

            sb.Append("}\n");
        }

        return sb.ToString();
    }

    /// <summary><c>using Csd;</c> first, then plain usings (<c>System</c> first, then by name), then static usings and aliases.</summary>
    public static IReadOnlyList<string> Usings(IEnumerable<string> usings)
    {
        const string Csd = "using Csd;";
        static int Rank(string u) => u.StartsWith("using static ", StringComparison.Ordinal) ? 3 : u.Contains('=', StringComparison.Ordinal) ? 4 : u is "using System;" || u.StartsWith("using System.", StringComparison.Ordinal) ? 1 : 2;
        return [Csd, .. usings.Where(u => u != Csd).Distinct(StringComparer.Ordinal).OrderBy(Rank).ThenBy(u => u.TrimEnd(';'), StringComparer.Ordinal)];
    }

    /// <summary>One <c>Ns.*</c> per namespace, in order, without namespaces already covered (<c>N.*</c> covers <c>N.M</c>); types of the global namespace by name.</summary>
    public static IReadOnlyList<string> IncludePatterns(IEnumerable<CodeType> types)
    {
        var patterns = types.Select(t => t.Namespace.Length > 0 ? $"{t.Namespace}.*" : TypeFilter.Plain(t.Id)).Distinct(StringComparer.Ordinal).ToList();
        return [.. patterns.Where(p => !patterns.Any(q => q != p && q.EndsWith(".*", StringComparison.Ordinal) && p.StartsWith(q[..^1], StringComparison.Ordinal)))];
    }
}
