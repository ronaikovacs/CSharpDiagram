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

    public static string SetMultiplicity(SetMultiplicityEdit edit, EditContext c)
    {
        var (owner, _, member) = Elements.Find(c, edit.Member);
        if (member is null || member.IsSynthesized || member.Kind is not (MemberKind.Field or MemberKind.Property))
        {
            throw EditFailure.Invalid("Only the multiplicity of fields and properties can be changed here.");
        }

        var typeSyntax = member.Syntax switch
        {
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax d } => d.Type,
            PropertyDeclarationSyntax p => p.Type,
            _ => throw EditFailure.Invalid($"'{member.Name}' has no type to change."),
        };
        var source = c.Model.Tree.GetText();
        var text = source.WithChanges(new TextChange(typeSyntax.Span, NewType(typeSyntax, edit.Multiplicity))).ToString();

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

    /// <summary><c>one</c> → <c>T</c>, <c>zeroOrOne</c> → <c>T?</c>, <c>many</c> → the existing collection or array, else <c>List&lt;T&gt;</c>.</summary>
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
            if (CollectionNames.IsDictionary(simple) || CollectionNames.IsLookup(simple))
            {
                throw EditFailure.Invalid("A dictionary's multiplicity comes from its key; it cannot be changed here.");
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

    private static GenericNameSyntax? Generic(TypeSyntax type) => type switch
    {
        GenericNameSyntax g => g,
        QualifiedNameSyntax { Right: GenericNameSyntax g } => g,
        AliasQualifiedNameSyntax { Name: GenericNameSyntax g } => g,
        _ => null,
    };
}
