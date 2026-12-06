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
            if (_types.ContainsKey(candidate + arity))
            {
                return candidate + arity;
            }
        }

        return null;
    }

    private IEnumerable<string> Candidates(string name, TypeDecl context)
    {
        var isGlobal = name.StartsWith(GlobalPrefix, StringComparison.Ordinal);
        if (isGlobal)
        {
            yield return name[GlobalPrefix.Length..];
            yield break;
        }

        var usings = model.Usings.Where(u => InScope(u.Namespace, context.Namespace)).ToList();

        // An alias as the first segment (using D = Shop.Data; D.IRepository) or the whole name (using R = Shop.Data.Repo;).
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        var head = dot < 0 ? name : name[..dot];
        var alias = usings.LastOrDefault(u => u.Alias == head);
        if (alias is not null)
        {
            var target = Strip(alias.Name);
            yield return dot < 0 ? target : $"{target}{name[dot..]}";
            yield break;
        }

        // Nested in the context type or one of its containers, innermost first.
        for (var type = context; type is not null; type = type.ContainingTypeId is null ? null : Find(type.ContainingTypeId))
        {
            yield return $"{type.Id}.{name}";
        }

        // The enclosing namespaces, innermost first, then the global namespace.
        for (var ns = context.Namespace; ns.Length > 0; ns = Parent(ns))
        {
            yield return $"{ns}.{name}";
        }

        yield return name;

        foreach (var import in usings.Where(u => u.Alias is null && !u.IsStatic))
        {
            yield return $"{Strip(import.Name)}.{name}";
        }
    }

    private static string Strip(string name) => name.StartsWith(GlobalPrefix, StringComparison.Ordinal) ? name[GlobalPrefix.Length..] : name;

    private static string Parent(string ns)
    {
        var dot = ns.LastIndexOf('.');
        return dot < 0 ? "" : ns[..dot];
    }

    private static bool InScope(string usingNamespace, string ns) =>
        usingNamespace.Length == 0 || usingNamespace == ns || ns.StartsWith(usingNamespace + ".", StringComparison.Ordinal);
}
