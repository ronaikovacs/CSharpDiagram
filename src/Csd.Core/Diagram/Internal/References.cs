using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// T-0112: the types a type names (base list, member and parameter types, type arguments included) that the file does not
/// declare, as simple names in first-seen order: what *Add Referenced Type…* can pull in.
/// </summary>
internal static class References
{
    /// <summary>C# keyword types and the special names <see cref="TypeRef"/> uses for arrays, tuples and pointers.</summary>
    private static readonly HashSet<string> Skipped = new(StringComparer.Ordinal)
    {
        "bool", "byte", "sbyte", "char", "decimal", "double", "float", "int", "uint", "nint", "nuint", "long", "ulong", "short",
        "ushort", "object", "string", "void", "dynamic", "var", "[]", "(,)", "*",
    };

    public static IReadOnlyList<string>? Of(TypeDecl type, CsdModel model)
    {
        var declared = model.Types.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        var found = new List<string>();
        void Add(TypeRef? reference, IReadOnlyCollection<string> typeParameters)
        {
            if (reference is null)
            {
                return;
            }

            var name = reference.Name[(reference.Name.LastIndexOf('.') + 1)..];
            if (!Skipped.Contains(name) && !declared.Contains(name) && !typeParameters.Contains(name) && !found.Contains(name))
            {
                found.Add(name);
            }

            foreach (var argument in reference.Arguments)
            {
                Add(argument, typeParameters);
            }
        }

        // A nested type sees the type parameters of its containing types too.
        var own = new List<string>();
        for (var t = type; t is not null; t = t.ContainingTypeId is { } outer ? model.FindType(outer) : null)
        {
            own.AddRange(t.TypeParameters);
        }

        foreach (var reference in type.BaseTypes)
        {
            Add(reference, own);
        }

        foreach (var member in type.Members)
        {
            var typeParameters = own.Concat(member.TypeParameters).ToList();
            Add(member.Type, typeParameters);
            foreach (var parameter in member.Parameters)
            {
                Add(parameter.Type, typeParameters);
            }
        }

        return found.Count == 0 ? null : found;
    }
}
