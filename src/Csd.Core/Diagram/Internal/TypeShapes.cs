using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>What a member's type means for an association (csd-syntax 5.1).</summary>
/// <param name="Target">The unwrapped target type.</param>
/// <param name="Multiplicity">The derived multiplicity at the target end.</param>
/// <param name="Key">The dictionary key type for a qualified association, or null.</param>
internal sealed record Unwrapped(TypeRef Target, string Multiplicity, TypeRef? Key);

/// <summary>Unwrapping of nullable, array, collection and dictionary types (csd-syntax 5.1, 5.3).</summary>
internal static class TypeShapes
{
    /// <summary>The association target of a field or property type.</summary>
    public static Unwrapped Unwrap(TypeRef type)
    {
        if (Dictionary(type) is var (key, value))
        {
            var inner = Unwrap(value);
            return new Unwrapped(inner.Target, IsMany(value) || CollectionNames.IsLookup(SimpleName(type.Name)) ? "*" : "0..1", key);
        }

        if (Element(type) is { } element)
        {
            return new Unwrapped(Unwrap(element).Target, "*", null);
        }

        return type.IsNullable
            ? new Unwrapped(type with { IsNullable = false, Text = type.Text.TrimEnd('?') }, "0..1", null)
            : new Unwrapped(type, "1", null);
    }

    /// <summary>
    /// The types a reference refers to, for dependencies (csd-syntax 5.3): unwrapped as in 5.1, and for other generic
    /// types the type itself and each type argument.
    /// </summary>
    public static IEnumerable<TypeRef> Referenced(TypeRef type)
    {
        if (Dictionary(type) is var (key, value))
        {
            return Referenced(key).Concat(Referenced(value));
        }

        if (Element(type) is { } element)
        {
            return Referenced(element);
        }

        if (type.Name == "(,)")
        {
            return type.Arguments.SelectMany(Referenced);
        }

        var plain = type.IsNullable ? type with { IsNullable = false, Text = type.Text.TrimEnd('?') } : type;
        return [plain, .. type.Arguments.SelectMany(Referenced)];
    }

    /// <summary>The parts of a key: the elements of a tuple with their names, otherwise the key itself without a name.</summary>
    public static IReadOnlyList<(string? Name, TypeRef Type)> KeyParts(TypeRef key) =>
        key.Name == "(,)" ? [.. key.Arguments.Select((type, i) => (key.ElementNames.ElementAtOrDefault(i), type))] : [(null, key)];

    private static bool IsMany(TypeRef type) => Element(type) is not null || Dictionary(type) is not null;

    private static TypeRef? Element(TypeRef type) => type switch
    {
        { Name: "[]" or "*", Arguments: [var element] } => element,
        { Arguments: [var element] } when CollectionNames.IsCollection(SimpleName(type.Name)) => element,
        _ => null,
    };

    /// <summary>The key and value type of a dictionary or an <c>ILookup</c>, or null.</summary>
    private static (TypeRef Key, TypeRef Value)? Dictionary(TypeRef type) =>
        type is { Arguments: [var key, var value] } && SimpleName(type.Name) is var name && (CollectionNames.IsDictionary(name) || CollectionNames.IsLookup(name)) ? (key, value) : null;

    private static string SimpleName(string name)
    {
        var start = Math.Max(name.LastIndexOf('.'), name.LastIndexOf(':'));
        return name[(start + 1)..];
    }
}
