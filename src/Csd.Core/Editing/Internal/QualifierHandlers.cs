using Csd.Core.Contracts;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary><c>setQualifier</c> (diagram-contract 5.2, T-0162): the key type of a qualified association and the names in it.</summary>
internal static class QualifierHandlers
{
    private const string Attribute = "Qualifier";

    /// <summary>Names C# does not allow for a tuple element.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "CompareTo", "Deconstruct", "Equals", "GetHashCode", "Rest", "ToString",
    };

    public static string Set(SetQualifierEdit edit, EditContext c)
    {
        var parts = edit.Qualifiers.Select((q, i) => Checked(q, i, edit.Qualifiers.Count)).ToList();
        var names = parts.Select(p => p.Name).OfType<string>().ToList();
        if (names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw EditFailure.Invalid($"Two qualifiers are called '{twice.Key}'.");
        }

        var text = MemberHandlers.Retype(edit.Member, c, "Only the qualifiers of fields and properties can be changed here.", type => NewType(type, parts));
        var (owner, _, _) = Elements.Find(c, edit.Member);
        static bool IsQualifier(A a) => a is A.Qualifier or A.Invalid { Name: Attribute };

        // A tuple has the names itself; a single key takes its name from the attribute.
        return parts is [{ Name: { } name }]
            ? AttributeWriter.Set(text, owner, Attribute, AttributeWriter.Literal(name), IsQualifier)
            : AttributeWriter.RemoveAll(text, owner, IsQualifier);
    }

    private static QualifierPart Checked(QualifierPart part, int index, int count)
    {
        var name = string.IsNullOrWhiteSpace(part.Name) ? null : part.Name.Trim();
        var type = part.Type.Trim();
        if (type.Length == 0)
        {
            throw EditFailure.Invalid(name is null ? "A qualifier needs a type." : $"The qualifier '{name}' needs a type.");
        }

        MemberWriter.CheckType(type, false);
        if (count == 1 && SyntaxFactory.ParseTypeName(type) is TupleTypeSyntax)
        {
            throw EditFailure.Invalid("Add one qualifier for each part of the tuple.");
        }

        if (name is null)
        {
            return new QualifierPart(type);
        }

        if (!SyntaxFacts.IsValidIdentifier(name))
        {
            throw EditFailure.Invalid($"'{name}' is not a C# identifier.");
        }

        if (count == 1)
        {
            return new QualifierPart(type, name);
        }

        // C# has Item1, Item2, … for the parts of a tuple; written at their own place they say nothing new.
        if (name == $"Item{index + 1}")
        {
            return new QualifierPart(type);
        }

        return Reserved.Contains(name) || (name.StartsWith("Item", StringComparison.Ordinal) && name.Length > 4 && name[4] != '0' && name[4..].All(char.IsAsciiDigit))
            ? throw EditFailure.Invalid($"C# does not allow the name '{name}' here.")
            : new QualifierPart(type, name);
    }

    private static string KeyText(IReadOnlyList<QualifierPart> parts) => parts is [var only]
        ? only.Type
        : $"({string.Join(", ", parts.Select(p => p.Name is { } name ? $"{p.Type} {Escaped(name)}" : p.Type))})";

    private static string Escaped(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";

    private static string NewType(TypeSyntax type, IReadOnlyList<QualifierPart> parts)
    {
        var plain = type is NullableTypeSyntax nullable ? nullable.ElementType : type;
        if (MemberHandlers.Generic(plain) is { } generic && MemberHandlers.IsQualified(generic))
        {
            var (key, value) = (generic.TypeArgumentList.Arguments[0], generic.TypeArgumentList.Arguments[1]);
            var text = type.ToString();
            if (parts.Count > 0)
            {
                return text[..(key.SpanStart - type.SpanStart)] + KeyText(parts) + text[(key.Span.End - type.SpanStart)..];
            }

            var many = MemberHandlers.WithoutNullable(value);
            return (MemberHandlers.Values(value).IsMany ? many : $"List<{many}>") + (type is NullableTypeSyntax ? "?" : "");
        }

        if (parts.Count == 0)
        {
            return type.ToString();
        }

        // `List<Product>` and `Product` both become one Product per key; `*` is a choice of its own (setMultiplicity).
        var (single, isMany) = MemberHandlers.Values(plain);
        return $"Dictionary<{KeyText(parts)}, {MemberHandlers.WithoutNullable(single)}>{(isMany && type is NullableTypeSyntax ? "?" : "")}";
    }
}
