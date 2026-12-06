using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Boxes without position (csd-syntax 3.6, 3.7; diagram-contract 4.1): header, compartments with member lines, size.
/// <c>Bounds.X</c> and <c>Bounds.Y</c> are set later by the layout.
/// </summary>
internal sealed class BoxBuilder(CsdModel model, VisibilityResolver visibility, EdgeDeriver edges, IReadOnlySet<string> nestedWithEdge, TextMeasurer measurer)
{
    private readonly TextMetrics _m = measurer.Metrics;

    public Box Build(TypeDecl type)
    {
        var header = Header(type);
        var headerLines = header.Stereotype is null ? 1 : 2;
        var headerHeight = (headerLines * _m.LineHeight) + _m.Padding;
        var collapsed = type.Attributes.Any(a => a is A.Collapsed);

        var compartments = new List<Compartment>();
        var widest = Math.Max(measurer.Width(header.Name), header.Stereotype is null ? 0 : measurer.Width($"«{header.Stereotype}»"));
        var top = headerHeight;
        if (!collapsed)
        {
            var formatter = new MemberFormatter(model.File.MemberStyle, type.Name);
            foreach (var (kind, members) in Groups(type))
            {
                var lines = new List<MemberLine>();
                foreach (var member in members)
                {
                    var text = formatter.Format(member);
                    widest = Math.Max(widest, measurer.Width(text));
                    lines.Add(new MemberLine(member.Id, text, member.IsAbstract, member.IsStatic, top + ((lines.Count + 1) * _m.LineHeight), member.Source, member.Doc));
                }

                compartments.Add(new Compartment(kind, top, lines));
                top += (lines.Count * _m.LineHeight) + _m.Padding;
            }
        }

        var size = type.Attributes.OfType<A.Size>().LastOrDefault();
        var width = size?.Width ?? widest + (2 * _m.Padding);
        var height = size?.Height ?? top;
        var color = type.Attributes.OfType<A.Color>().LastOrDefault();
        return new Box(
            type.Id,
            type.Kind,
            header,
            new Rect(0, 0, width, height),
            type.Attributes.Any(a => a is A.Position),
            size is not null,
            collapsed,
            compartments,
            type.Source,
            color?.Value.ToLowerInvariant(),
            type.Doc);
    }

    /// <summary>Non-empty compartments in drawing order. Members drawn as edges and hidden members are not listed (3.6).</summary>
    private IEnumerable<(CompartmentKind Kind, List<MemberDecl> Members)> Groups(TypeDecl type)
    {
        var listed = type.Members.Where(m => !visibility.IsHidden(m) && edges.AssociationTarget(type, m) is null).ToList();
        var groups = new (CompartmentKind, List<MemberDecl>)[]
        {
            (CompartmentKind.Literals, [.. listed.Where(m => m.Kind == MemberKind.EnumLiteral)]),
            (CompartmentKind.Attributes, [.. listed.Where(m => m.Kind is MemberKind.Field or MemberKind.Property or MemberKind.Event)]),
            (CompartmentKind.Operations, [.. listed.Where(m => m.Kind is MemberKind.Method or MemberKind.Constructor or MemberKind.Indexer or MemberKind.Operator or MemberKind.ConversionOperator)]),
        };
        return groups.Where(g => g.Item2.Count > 0);
    }

    private BoxHeader Header(TypeDecl type)
    {
        var name = type.ContainingTypeId is not null && !nestedWithEdge.Contains(type.Id) ? visibility.DisplayName(type) : type.Name;
        if (type.TypeParameters.Count > 0)
        {
            name += $"<{string.Join(", ", type.TypeParameters)}>";
        }

        if (model.File.ShowTypeVisibility)
        {
            name = $"{Symbols.Of(type.Visibility)} {name}";
        }

        var stereotype = type.Kind switch
        {
            TypeKind.Interface => "interface",
            TypeKind.Enum => "enumeration",
            TypeKind.Struct => "struct",
            TypeKind.Record => "record",
            TypeKind.RecordStruct => "record struct",
            TypeKind.Delegate => "delegate",
            _ => null,
        };
        return new BoxHeader(name, type.IsAbstract && type.Kind is TypeKind.Class or TypeKind.Record, type.IsStatic, stereotype);
    }
}
