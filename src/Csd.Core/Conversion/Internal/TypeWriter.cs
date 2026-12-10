using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Conversion.Internal;

/// <summary>
/// Writes one type of the code as it appears in a <c>.csd</c> (csd-syntax 6.1 steps 3-4, D-75, D-76): merged parts,
/// stripped members, records and primary constructors expanded (3.5), nested types inside.
/// </summary>
internal static class TypeWriter
{
    private const string Indent = "    ";

    private enum Group
    {
        Field,
        Property,
        Operation,
        Type,
        EnumMember,
    }

    /// <summary>The type's text, every line indented by <paramref name="indent"/>, ending with a line break.</summary>
    public static string Write(IReadOnlyList<MemberDeclarationSyntax> parts, string indent = "")
    {
        var sb = new StringBuilder();
        Write(sb, parts, indent);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, IReadOnlyList<MemberDeclarationSyntax> parts, string indent)
    {
        var first = parts[0];
        WriteDoc(sb, parts.Select(DocLines).FirstOrDefault(d => d.Count > 0) ?? [], indent);
        if (first is DelegateDeclarationSyntax)
        {
            WriteLines(sb, Stripper.Text(first)!, indent);
            return;
        }

        var types = parts.Cast<BaseTypeDeclarationSyntax>().ToList();
        sb.Append(indent).Append(Header(types)).Append('\n');
        sb.Append(indent).Append("{\n");
        var items = first is EnumDeclarationSyntax e ? EnumMembers(e) : Members(types.Cast<TypeDeclarationSyntax>().ToList());
        for (var i = 0; i < items.Count; i++)
        {
            var (group, doc, text) = items[i];
            if (i > 0 && (doc.Count > 0 || group != items[i - 1].Group || group == Group.Type))
            {
                sb.Append('\n');
            }

            if (group == Group.Type)
            {
                WriteLines(sb, text.TrimEnd('\n'), indent + Indent);
                continue;
            }

            WriteDoc(sb, doc, indent + Indent);
            WriteLines(sb, text, indent + Indent);
        }

        sb.Append(indent).Append("}\n");
    }

    private static List<(Group Group, IReadOnlyList<string> Doc, string Text)> EnumMembers(EnumDeclarationSyntax e)
    {
        var items = new List<(Group, IReadOnlyList<string>, string)>();
        for (var i = 0; i < e.Members.Count; i++)
        {
            var member = e.Members[i];
            var text = member.WithAttributeLists(default).WithoutTrivia().NormalizeWhitespace().ToFullString();
            items.Add((Group.EnumMember, DocLines(member), i < e.Members.Count - 1 ? text + "," : text));
        }

        return items;
    }

    private static List<(Group Group, IReadOnlyList<string> Doc, string Text)> Members(List<TypeDeclarationSyntax> parts)
    {
        var items = new List<(Group Group, IReadOnlyList<string> Doc, string Text)>();
        items.AddRange(PrimaryConstructor(parts));
        var nested = new Dictionary<string, List<MemberDeclarationSyntax>>(StringComparer.Ordinal);
        var nestedOrder = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in parts.SelectMany(p => p.Members))
        {
            switch (member)
            {
                case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax:
                    var name = Names.Of(member);
                    if (!nested.TryGetValue(name, out var list))
                    {
                        nested.Add(name, list = []);
                        nestedOrder.Add(name);
                        list.Add(member);
                    }
                    else if (Names.IsPartial(member) && Names.IsPartial(list[0]))
                    {
                        list.Add(member);
                    }

                    break;
                case FieldDeclarationSyntax or PropertyDeclarationSyntax or IndexerDeclarationSyntax or EventDeclarationSyntax
                    or EventFieldDeclarationSyntax or BaseMethodDeclarationSyntax:
                    if (member.Parent is InterfaceDeclarationSyntax && member.Modifiers.Any(m => m.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword))
                    {
                        // D-174: interface members in a .csd are public; the others are implementation.
                        break;
                    }

                    foreach (var single in OnePerVariable(member))
                    {
                        var text = Stripper.Text(single);
                        if (text is not null && seen.Add(text))
                        {
                            // Partial methods: the declaration and the implementation strip to the same text.
                            items.Add((GroupOf(member), DocLines(member), text));
                        }
                    }

                    break;
            }
        }

        foreach (var name in nestedOrder)
        {
            items.Add((Group.Type, [], Write(nested[name], "")));
        }

        return items;
    }

    /// <summary>A record's properties and constructor, or a class's or struct's constructor (csd-syntax 3.5).</summary>
    private static IEnumerable<(Group, IReadOnlyList<string>, string)> PrimaryConstructor(List<TypeDeclarationSyntax> parts)
    {
        if (parts.FirstOrDefault(p => p.ParameterList is not null) is not { ParameterList: { } parameters } part)
        {
            yield break;
        }

        if (part is RecordDeclarationSyntax record)
        {
            var declared = parts.SelectMany(p => p.Members).SelectMany(DeclaredNames).ToHashSet(StringComparer.Ordinal);
            var mutable = record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) && !parts.Any(p => p.Modifiers.Any(SyntaxKind.ReadOnlyKeyword));
            foreach (var parameter in parameters.Parameters.Where(p => !declared.Contains(p.Identifier.ValueText)))
            {
                var type = Stripper.Text(parameter.Type!)!;
                yield return (Group.Property, [], $"public {type} {parameter.Identifier.ValueText} {{ get; {(mutable ? "set" : "init")}; }}");
            }
        }

        yield return (Group.Operation, [], $"public {part.Identifier.ValueText}{Stripper.Text(parameters)};");
    }

    /// <summary>A field declaring several variables as one declaration per variable (csd-syntax 3.2, D-173).</summary>
    private static IEnumerable<MemberDeclarationSyntax> OnePerVariable(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax { Declaration.Variables.Count: > 1 } f =>
            f.Declaration.Variables.Select(v => f.WithDeclaration(f.Declaration.WithVariables(SyntaxFactory.SingletonSeparatedList(v)))),
        EventFieldDeclarationSyntax { Declaration.Variables.Count: > 1 } e =>
            e.Declaration.Variables.Select(v => e.WithDeclaration(e.Declaration.WithVariables(SyntaxFactory.SingletonSeparatedList(v)))),
        _ => [member],
    };

    private static IEnumerable<string> DeclaredNames(MemberDeclarationSyntax member) => member switch
    {
        PropertyDeclarationSyntax p => [p.Identifier.ValueText],
        BaseFieldDeclarationSyntax f => f.Declaration.Variables.Select(v => v.Identifier.ValueText),
        _ => [],
    };

    private static Group GroupOf(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax => Group.Field,
        PropertyDeclarationSyntax or IndexerDeclarationSyntax or EventDeclarationSyntax or EventFieldDeclarationSyntax => Group.Property,
        _ => Group.Operation,
    };

    /// <summary>Modifiers of all parts without <c>partial</c>, keyword, name, type parameters, base types of all parts, constraints.</summary>
    private static string Header(List<BaseTypeDeclarationSyntax> parts)
    {
        var first = parts[0];
        var modifiers = parts.SelectMany(p => p.Modifiers).Where(m => !m.IsKind(SyntaxKind.PartialKeyword)).Select(m => m.Text).Distinct(StringComparer.Ordinal);
        var keyword = first switch
        {
            RecordDeclarationSyntax r when !r.ClassOrStructKeyword.IsKind(SyntaxKind.None) => $"record {r.ClassOrStructKeyword.Text}",
            RecordDeclarationSyntax => "record",
            ClassDeclarationSyntax => "class",
            StructDeclarationSyntax => "struct",
            InterfaceDeclarationSyntax => "interface",
            _ => "enum",
        };
        var sb = new StringBuilder();
        foreach (var modifier in modifiers)
        {
            sb.Append(modifier).Append(' ');
        }

        sb.Append(keyword).Append(' ').Append(first.Identifier.ValueText);
        if (first is TypeDeclarationSyntax { TypeParameterList: { } typeParameters })
        {
            sb.Append(Stripper.Text(typeParameters));
        }

        var bases = parts
            .SelectMany(p => p.BaseList?.Types ?? default)
            .Select(b => Stripper.Text(b is PrimaryConstructorBaseTypeSyntax primary ? primary.Type : b.Type)!)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (bases.Count > 0)
        {
            sb.Append(" : ").AppendJoin(", ", bases);
        }

        var constraints = parts.OfType<TypeDeclarationSyntax>().FirstOrDefault(p => p.ConstraintClauses.Count > 0)?.ConstraintClauses ?? default;
        foreach (var clause in constraints)
        {
            sb.Append(' ').Append(Stripper.Text(clause));
        }

        return sb.ToString();
    }

    /// <summary>The XML doc comment lines (<c>///</c>) before a declaration, trimmed.</summary>
    internal static IReadOnlyList<string> DocLines(SyntaxNode node) =>
        [.. node.GetLeadingTrivia()
            .Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            .SelectMany(t => t.ToFullString().Split('\n'))
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)];

    private static void WriteDoc(StringBuilder sb, IReadOnlyList<string> lines, string indent)
    {
        foreach (var line in lines)
        {
            sb.Append(indent).Append(line).Append('\n');
        }
    }

    private static void WriteLines(StringBuilder sb, string text, string indent)
    {
        foreach (var line in text.Split('\n'))
        {
            sb.Append(line.Length == 0 ? "" : indent).Append(line).Append('\n');
        }
    }
}
