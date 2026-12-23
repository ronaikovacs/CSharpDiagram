using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary><c>renameMember</c> and <c>setMultiplicity</c> (diagram-contract 5.2, D-101, D-102, D-108, D-111).</summary>
internal static class MemberHandlers
{
    public static string Rename(RenameMemberEdit edit, EditContext c)
    {
        var (owner, type, member) = Elements.Find(c, edit.Member);
        if (member is null || member.IsSynthesized || member.Kind is not (MemberKind.Field or MemberKind.Property or MemberKind.Event))
        {
            throw EditFailure.Invalid("Only fields, properties and events can be renamed here.");
        }

        var name = edit.Name;
        if (!SyntaxFacts.IsValidIdentifier(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
        {
            throw EditFailure.Invalid($"'{name}' is not a C# identifier.");
        }

        if (name == member.Name)
        {
            return c.Text;
        }

        if (name == type.Name || type.TypeParameters.Contains(name) || type.Members.Any(m => m.Name == name) || c.Model.Types.Any(t => t.ContainingTypeId == type.Id && t.Name == name))
        {
            throw EditFailure.Invalid($"'{type.Name}' already has a member called '{name}'.");
        }

        // D-111: in format 0.1 a Label text follows the name; 0.2 has none (D-108).
        var text = c.Text;
        var labels = c.Model.File.Format == "0.1" ? member.Attributes.OfType<A.Label>().Count() : 0;
        for (var i = 0; i < labels; i++)
        {
            text = AttributeWriter.ReplaceAt(text, owner, a => a is A.Label, i, "Label", args => string.Join(", ", [AttributeWriter.Literal(name), .. args.Skip(1)]));
        }

        var renamed = CsdParser.Parse(text).FindType(type.Id)!.Members.First(m => m.Id == member.Id);
        var identifier = renamed.Syntax switch
        {
            VariableDeclaratorSyntax v => v.Identifier,
            PropertyDeclarationSyntax p => p.Identifier,
            EventDeclarationSyntax e => e.Identifier,
            _ => throw EditFailure.Invalid($"'{member.Name}' has no name to change."),
        };
        return renamed.Syntax.SyntaxTree.GetText().WithChanges(new TextChange(identifier.Span, name)).ToString();
    }

    public static string SetMultiplicity(SetMultiplicityEdit edit, EditContext c) =>
        Retype(edit.Member, c, "Only the multiplicity of fields and properties can be changed here.", type => NewType(type, edit.Multiplicity));

    /// <summary>Rewrites the type of a field or property and removes the multiplicity arguments of its kind attribute.</summary>
    internal static string Retype(string id, EditContext c, string notHere, Func<TypeSyntax, string> newType)
    {
        var (owner, _, member) = Elements.Find(c, id);
        if (member is null || member.IsSynthesized || member.Kind is not (MemberKind.Field or MemberKind.Property))
        {
            throw EditFailure.Invalid(notHere);
        }

        var typeSyntax = member.Syntax switch
        {
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax d } => d.Type,
            PropertyDeclarationSyntax p => p.Type,
            _ => throw EditFailure.Invalid($"'{member.Name}' has no type to change."),
        };
        var source = c.Model.Tree.GetText();
        var text = source.WithChanges(new TextChange(typeSyntax.Span, newType(typeSyntax))).ToString();

        // D-108: the type says the multiplicity; the kind attribute's multiplicity arguments go.
        var kind = CsdParser.Parse(text).FindType(((Owner.Member)owner).TypeId)!.Members.First(m => m.Id == member.Id).Attributes.OfType<A.EdgeKind>().LastOrDefault();
        if (kind is null || (kind.Multiplicity is null && kind.OwnerMultiplicity is null))
        {
            return text;
        }

        return kind.Kind == AssociationKind.Association
            ? AttributeWriter.RemoveAll(text, owner, a => a is A.EdgeKind { Kind: AssociationKind.Association })
            : AttributeWriter.Set(text, owner, kind.Kind.ToString(), null, a => a is A.EdgeKind);
    }

    /// <summary><c>one</c> → <c>T</c>, <c>zeroOrOne</c> → <c>T?</c>, <c>many</c> → the existing collection or array, else <c>List&lt;T&gt;</c>. Of a dictionary, only the value type changes.</summary>
    internal static string NewType(TypeSyntax type, Multiplicity multiplicity)
    {
        var outer = type switch
        {
            NullableTypeSyntax n => n.ElementType,
            _ when Generic(type) is { Identifier.ValueText: "Nullable", TypeArgumentList.Arguments: [var value] } => value,
            _ => type,
        };
        TypeSyntax? element = null;
        if (outer is ArrayTypeSyntax { RankSpecifiers.Count: 1 } array)
        {
            element = array.ElementType;
        }
        else if (Generic(outer) is { } generic)
        {
            var simple = generic.Identifier.ValueText;
            if (IsQualified(generic))
            {
                return NewQualifiedType(type, generic, multiplicity);
            }

            if (CollectionNames.IsCollection(simple) && generic.TypeArgumentList.Arguments.Count == 1)
            {
                element = generic.TypeArgumentList.Arguments[0];
            }
        }

        var single = element ?? outer;
        var plain = (single is NullableTypeSyntax inner ? inner.ElementType : single).ToString();
        return multiplicity switch
        {
            Multiplicity.One => plain,
            Multiplicity.ZeroOrOne => $"{plain}?",
            _ => element is not null ? outer.ToString() : $"List<{plain}>",
        };
    }

    /// <summary>True for a dictionary or <c>ILookup</c> with its two type arguments (csd-syntax 5.1).</summary>
    internal static bool IsQualified(GenericNameSyntax generic) =>
        generic.TypeArgumentList.Arguments.Count == 2
        && (CollectionNames.IsDictionary(generic.Identifier.ValueText) || CollectionNames.IsLookup(generic.Identifier.ValueText));

    /// <summary><c>zeroOrOne</c> → one value per key, <c>many</c> → a collection of values; the dictionary and its key stay (T-0161).</summary>
    private static string NewQualifiedType(TypeSyntax type, GenericNameSyntax generic, Multiplicity multiplicity)
    {
        if (multiplicity == Multiplicity.One)
        {
            throw EditFailure.Invalid("A key may have no value, so a qualified association is 0..1 or *.");
        }

        var value = generic.TypeArgumentList.Arguments[1];
        var (single, isMany) = Values(value);
        var isLookup = CollectionNames.IsLookup(generic.Identifier.ValueText);
        var text = type.ToString();
        string WithValue(string written) => text[..(value.SpanStart - type.SpanStart)] + written + text[(value.Span.End - type.SpanStart)..];
        if (multiplicity == Multiplicity.Many)
        {
            return isMany || isLookup ? text : WithValue($"List<{WithoutNullable(value)}>");
        }

        if (Generic(single is NullableTypeSyntax optional ? optional.ElementType : single) is { } inner && IsQualified(inner))
        {
            throw EditFailure.Invalid("The values are dictionaries themselves, so there can be many for one key.");
        }

        var changed = WithValue(WithoutNullable(single));
        if (!isLookup)
        {
            return changed;
        }

        // A qualified name (System.Linq.ILookup) stays qualified, so that it needs no using.
        var name = generic.Parent is NameSyntax qualified ? qualified : generic;
        var dictionary = generic.Parent is NameSyntax ? "global::System.Collections.Generic.Dictionary" : "Dictionary";
        return changed[..(name.SpanStart - type.SpanStart)] + dictionary + changed[(generic.Identifier.Span.End - type.SpanStart)..];
    }

    /// <summary>The innermost element type of nested arrays and collections, and whether there was one.</summary>
    internal static (TypeSyntax Single, bool IsMany) Values(TypeSyntax type)
    {
        var plain = type is NullableTypeSyntax nullable ? nullable.ElementType : type;
        return plain switch
        {
            ArrayTypeSyntax array => (Values(array.ElementType).Single, true),
            _ when Generic(plain) is { TypeArgumentList.Arguments: [var element] } generic && CollectionNames.IsCollection(generic.Identifier.ValueText) => (Values(element).Single, true),
            _ => (type, Generic(plain) is { } inner && IsQualified(inner)),
        };
    }

    internal static string WithoutNullable(TypeSyntax type) => (type is NullableTypeSyntax nullable ? nullable.ElementType : type).ToString();

    internal static GenericNameSyntax? Generic(TypeSyntax type) => type switch
    {
        GenericNameSyntax g => g,
        QualifiedNameSyntax { Right: GenericNameSyntax g } => g,
        AliasQualifiedNameSyntax { Name: GenericNameSyntax g } => g,
        _ => null,
    };
}
