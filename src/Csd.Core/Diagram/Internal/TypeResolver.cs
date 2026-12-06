using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Resolves a written type name to a type declared in the file (csd-syntax 4.4 <i>Matching</i>): nested types of the
/// context and its containers, the enclosing namespaces, <c>using</c> directives and aliases in scope, generic arity.
/// </summary>
internal sealed class TypeResolver(CsdModel model)
{
    private const string GlobalPrefix = "global::";

    private readonly Dictionary<string, TypeDecl> _types = model.Types.ToDictionary(t => t.Id, StringComparer.Ordinal);

    public TypeDecl? Find(string id) => _types.GetValueOrDefault(id);

    /// <summary>The id of the declared type <paramref name="reference"/> names, seen from <paramref name="context"/>; null if it is not declared.</summary>
    public string? Resolve(TypeRef reference, TypeDecl context)
    {
        if (reference.Name is "[]" or "(,)" or "*" or "")
        {
            return null;
        }

        var arity = reference.Arguments.Count == 0 ? "" : $"`{reference.Arguments.Count}";
        foreach (var candidate in Candidates(reference.Name, context))
        {
            // A candidate from a generic alias already carries its arity.
            var id = candidate.Contains('`', StringComparison.Ordinal) ? candidate : candidate + arity;
            if (_types.ContainsKey(id))
            {
                return id;
            }
        }

        return null;
    }

    /// <summary>
    /// Candidate ids in C# lookup order: nested types of the context and its containers, then per namespace level
    /// (innermost first) its own types followed by the aliases and usings declared at that level.
    /// </summary>
    /// <remarks>
    /// Approximations: usings are matched by namespace name, not by namespace block; a using also matches dotted names
    /// (<c>using Shop;</c> lets <c>Data.Line</c> resolve). Both are lenient, never stricter than C#.
    /// </remarks>
    private IEnumerable<string> Candidates(string name, TypeDecl context)
    {
        if (name.StartsWith(GlobalPrefix, StringComparison.Ordinal))
        {
            yield return name[GlobalPrefix.Length..];
            yield break;
        }

        for (var type = context; type is not null; type = type.ContainingTypeId is null ? null : Find(type.ContainingTypeId))
        {
            yield return $"{type.Id}.{name}";
        }

        var dot = name.IndexOf('.', StringComparison.Ordinal);
        var head = dot < 0 ? name : name[..dot];
        var rest = dot < 0 ? "" : name[dot..];
        for (var ns = context.Namespace; ; ns = Parent(ns))
        {
            yield return ns.Length == 0 ? name : $"{ns}.{name}";
            foreach (var import in model.Usings.Where(u => u.Namespace == ns))
            {
                if (import.Alias is not null)
                {
                    if (import.Alias == head)
                    {
                        yield return AliasTarget(import.Name) + rest;
                    }
                }
                else
                {
                    yield return $"{Strip(import.Name)}.{name}";
                }
            }

            if (ns.Length == 0)
            {
                break;
            }
        }
    }

    /// <summary>The alias target as an id prefix: <c>Shop.Data.IRepository&lt;Order&gt;</c> → <c>Shop.Data.IRepository`1</c>.</summary>
    private static string AliasTarget(string name)
    {
        var target = Strip(name);
        var open = target.IndexOf('<', StringComparison.Ordinal);
        if (open < 0)
        {
            return target;
        }

        var depth = 0;
        var arity = 1;
        foreach (var c in target[open..])
        {
            depth += c switch { '<' => 1, '>' => -1, _ => 0 };
            arity += c == ',' && depth == 1 ? 1 : 0;
        }

        return $"{target[..open]}`{arity}";
    }

    private static string Strip(string name) => name.StartsWith(GlobalPrefix, StringComparison.Ordinal) ? name[GlobalPrefix.Length..] : name;

    private static string Parent(string ns)
    {
        var dot = ns.LastIndexOf('.');
        return dot < 0 ? "" : ns[..dot];
    }
}
