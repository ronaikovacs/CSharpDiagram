using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Csd.Core.Contracts;

namespace Csd.Core.Export;

/// <summary>
/// T-0114: a <see cref="DiagramModel"/> as a Mermaid <c>classDiagram</c> (app-decisions <em>Export</em>). Only what the canvas
/// shows (hidden elements are not in the model; collapsed boxes have no members, D-202); layout is lost, Mermaid lays out itself.
/// Members are written in UML style whatever the file's member style (D-196); class ids come from box ids, labels show the drawn
/// name (D-197).
/// </summary>
public static class MermaidExporter
{
    /// <summary>Words Mermaid's class diagram grammar reads as statements; such ids get a <c>T_</c> prefix.</summary>
    private static readonly HashSet<string> Reserved = new(
        ["class", "classDiagram", "classDef", "cssClass", "note", "end", "direction", "style", "link", "click", "call", "callback", "namespace", "href"],
        StringComparer.Ordinal);

    /// <summary>The Mermaid text, <c>\n</c> line ends, ending with a line end.</summary>
    public static string Export(DiagramModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var ids = Ids(model.Boxes);
        var text = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            // YAML front matter: a double-quoted YAML string on one line.
            var title = model.Title.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
            text.Append("---\ntitle: \"").Append(Regex.Replace(title, @"\s*[\r\n]+\s*", " ")).Append("\"\n---\n");
        }

        text.Append("classDiagram\n");
        foreach (var box in model.Boxes)
        {
            WriteClass(text, box, ids[box.Id]);
        }

        foreach (var edge in model.Edges)
        {
            if (ids.TryGetValue(edge.Source, out var source) && ids.TryGetValue(edge.Target, out var target))
            {
                WriteEdge(text, edge, source, target);
            }
        }

        var ownerOf = OwnerBoxes(model);
        foreach (var note in model.Notes)
        {
            text.Append("  note ");
            if (ownerOf.TryGetValue(note.Owner, out var owner) && ids.TryGetValue(owner, out var id))
            {
                text.Append("for ").Append(id).Append(' ');
            }

            text.Append(Quoted(note.Text)).Append('\n');
        }

        return text.ToString();
    }

    private static Dictionary<string, string> Ids(IReadOnlyList<Box> boxes)
    {
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.Ordinal);
        // The last part of the id (the type's own name) when no other box has it, else the whole id (D-197).
        static string Short(string id) => id[(id.LastIndexOf('.') + 1)..];
        var shortCounts = boxes.GroupBy(b => Short(b.Id), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        foreach (var box in boxes)
        {
            var name = shortCounts[Short(box.Id)] == 1 ? Short(box.Id) : box.Id;
            var id = new string([.. name.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_')]);
            if (id.Length == 0 || char.IsAsciiDigit(id[0]))
            {
                id = "T_" + id;
            }

            if (Reserved.Contains(id))
            {
                id = "T_" + id;
            }

            var unique = id;
            for (var n = 2; !used.Add(unique); n++)
            {
                unique = id + "_" + n.ToString(CultureInfo.InvariantCulture);
            }

            ids[box.Id] = unique;
        }

        return ids;
    }

    /// <summary>Box id, member id and edge id → the box a note on it belongs to.</summary>
    private static Dictionary<string, string> OwnerBoxes(DiagramModel model)
    {
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var box in model.Boxes)
        {
            owners[box.Id] = box.Id;
            foreach (var line in box.Compartments.SelectMany(c => c.Lines))
            {
                owners.TryAdd(line.Id, box.Id);
            }
        }

        foreach (var edge in model.Edges)
        {
            owners.TryAdd(edge.Id, edge.Source);
            if (edge.Member is { } member)
            {
                owners.TryAdd(member, edge.Source);
            }
        }

        return owners;
    }

    /// <summary>Mermaid has no template boxes: the type parameters stay in the name.</summary>
    private static string Name(Box box) =>
        box.Template is null ? box.Header.Name : $"{box.Header.Name}<{string.Join(", ", (box.TypeParameters ?? []).Select(p => p.Name))}>";

    private static void WriteClass(StringBuilder text, Box box, string id)
    {
        text.Append("  class ").Append(id).Append("[\"").Append(Label(Name(box))).Append("\"]");
        var stereotype = Stereotype(box);
        var lines = box.Compartments.SelectMany(c => c.Lines).ToList();
        if (stereotype is null && lines.Count == 0)
        {
            text.Append('\n');
            return;
        }

        text.Append(" {\n");
        if (stereotype is not null)
        {
            text.Append("    <<").Append(stereotype).Append(">>\n");
        }

        foreach (var line in lines)
        {
            text.Append("    ").Append(Member(line, box.Kind)).Append('\n');
        }

        text.Append("  }\n");
    }

    private static string? Stereotype(Box box) => box.Kind switch
    {
        TypeKind.Interface => "interface",
        TypeKind.Enum => "enumeration",
        TypeKind.Struct => "struct",
        TypeKind.Record => "record",
        TypeKind.RecordStruct => "record struct",
        TypeKind.Delegate => "delegate",
        _ when box.Header.Italic => "abstract",
        _ when box.Header.Underline => "static",
        _ => box.Header.Stereotype,
    };

    private static string Member(MemberLine line, TypeKind owner)
    {
        var classifier = line.Underline ? "$" : line.Italic ? "*" : "";
        if (line.Spec is not { } spec)
        {
            // Indexers, operators, destructors …: the drawn text (UML or C# style) without its visibility, accessor list and
            // semicolon, with the UML visibility symbol in front.
            var drawn = Regex.Replace(line.Text.Trim(), @"\{[^}]*\}|;", "").Trim();
            drawn = Regex.Replace(drawn, @"^([+\-#~]\s*|((public|private|protected|internal)\s+)+)", "");
            return Visibility(line.Access) + Generic(drawn.Trim()) + classifier;
        }

        if (spec.Kind == MemberSpecKind.Literal || owner == TypeKind.Enum)
        {
            return spec.Name;
        }

        var visibility = Visibility(line.Access);
        var type = spec.Type is { } t ? Generic(t) : null;
        return spec.Kind switch
        {
            MemberSpecKind.Method or MemberSpecKind.Constructor =>
                visibility + spec.Name + "(" + string.Join(", ", (spec.Parameters ?? []).Select(p => p.Name + " : " + Generic(p.Type))) + ")"
                + (spec.Kind == MemberSpecKind.Method && type is not null and not "void" ? " " + type : "") + classifier,
            MemberSpecKind.Event => visibility + "event " + spec.Name + " : " + type + classifier,
            _ => visibility + spec.Name + (type is null ? "" : " : " + type) + classifier,
        };
    }

    private static string Visibility(Access access) => access switch
    {
        Access.Public => "+",
        Access.Private => "-",
        Access.Internal => "~",
        _ => "#",
    };

    /// <summary>The binding label on one line, <c>«bind» TKey → string, TItem → Product</c>.</summary>
    private static string? Binding(Edge edge)
    {
        var lines = edge.Labels.Where(l => l.Role == LabelRole.Binding).Select(l => l.Text).ToList();
        return lines.Count < 2 ? lines.FirstOrDefault() : $"{lines[0]} {string.Join(", ", lines.Skip(1))}";
    }

    private static void WriteEdge(StringBuilder text, Edge edge, string source, string target)
    {
        string? Label(LabelRole role) => edge.Labels.FirstOrDefault(l => l.Role == role)?.Text;
        var ownerMultiplicity = Label(LabelRole.OwnerMultiplicity);
        var multiplicity = Label(LabelRole.Multiplicity);
        var role = Label(LabelRole.RoleName) ?? Binding(edge);
        if (edge.Qualifier is { } qualifier)
        {
            role = (role is null ? "" : role + " ") + string.Join(", ", qualifier.Lines);
        }

        switch (edge.Kind)
        {
            case EdgeKind.Generalization:
                text.Append("  ").Append(target).Append(" <|-- ").Append(source);
                break;
            case EdgeKind.Realization:
                text.Append("  ").Append(target).Append(" <|.. ").Append(source);
                break;
            case EdgeKind.Nesting:
                text.Append("  ").Append(source).Append(" -- ").Append(target);
                role ??= "nested";
                break;
            default:
                var arrow = edge.Kind switch
                {
                    EdgeKind.Aggregation => "o--",
                    EdgeKind.Composition => "*--",
                    EdgeKind.Dependency => "..>",
                    _ => "-->",
                };
                text.Append("  ").Append(source);
                if (!string.IsNullOrWhiteSpace(ownerMultiplicity))
                {
                    text.Append(' ').Append(Quoted(ownerMultiplicity));
                }

                text.Append(' ').Append(arrow);
                if (!string.IsNullOrWhiteSpace(multiplicity))
                {
                    text.Append(' ').Append(Quoted(multiplicity));
                }

                text.Append(' ').Append(target);
                break;
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            text.Append(" : ").Append(Generic(role.Replace('\n', ' ')));
        }

        text.Append('\n');
    }

    /// <summary>
    /// <c>&lt;</c> and <c>&gt;</c> as Mermaid entity codes: Mermaid drops them as HTML otherwise, and its <c>~T~</c> generics
    /// fail on nested ones and in labels (checked with Mermaid 11).
    /// </summary>
    private static string Generic(string text) => text.Replace("<", "#lt;", StringComparison.Ordinal).Replace(">", "#gt;", StringComparison.Ordinal);

    /// <summary>A class label: generics and quotes as entity codes.</summary>
    private static string Label(string name) => Generic(name).Replace("\"", "#quot;", StringComparison.Ordinal);

    private static string Quoted(string text) =>
        "\"" + Generic(text).Replace("\"", "#quot;", StringComparison.Ordinal).Replace("\r", "", StringComparison.Ordinal).Replace("\n", "<br>", StringComparison.Ordinal) + "\"";
}
