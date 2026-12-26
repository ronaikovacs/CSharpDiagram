using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Boxes (csd-syntax 3.6, 3.7; diagram-contract 4.1): header, compartments with member lines, size, and the
/// <c>Position</c> if written; the layout places the others.
/// </summary>
internal sealed class BoxBuilder(CsdModel model, VisibilityResolver visibility, EdgeDeriver edges, IReadOnlySet<string> nestedWithEdge, TextMeasurer measurer)
{
    /// <summary>Between the middle of the box and the template box: room for a line to the top.</summary>
    private const double TemplateGap = 12;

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
                    lines.Add(new MemberLine(member.Id, text, member.IsAbstract, member.IsStatic, top + ((lines.Count + 1) * _m.LineHeight), member.Source, AuthoringState.ToAccess(member.Visibility), member.Doc, edges.ListedForNoEdge(type, member) ? true : null, AuthoringState.Spec(member, type)));
                }

                compartments.Add(new Compartment(kind, top, lines));
                top += (lines.Count * _m.LineHeight) + _m.Padding;
            }
        }

        var size = type.Attributes.OfType<A.Size>().LastOrDefault();
        // B-0001: sizes are whole units, so box borders and the anchors on them (and every Draw bend) are whole units too.
        var width = size?.Width ?? Math.Ceiling(widest + (2 * _m.Padding) - 1e-9);
        var height = size?.Height ?? Math.Ceiling(top - 1e-9);
        var color = type.Attributes.OfType<A.Color>().LastOrDefault();
        var position = type.Attributes.OfType<A.Position>().LastOrDefault();
        var bounds = new Rect(position?.X ?? 0, position?.Y ?? 0, width, height);
        var parameters = AuthoringState.TypeParameters(type);
        return new Box(
            type.Id,
            type.Kind,
            header,
            bounds,
            position is not null,
            size is not null,
            collapsed,
            compartments,
            type.Source,
            AuthoringState.ToAccess(type.Visibility),
            color?.Value.ToLowerInvariant(),
            type.Doc,
            AuthoringState.Shape(type),
            AuthoringState.MemberKinds(type),
            References.Of(type, model),
            parameters,
            parameters is null || !model.File.ShowTemplateBoxes ? null : Template(parameters, bounds));
    }

    /// <summary>The box with another size; its template box moves along.</summary>
    public Box Resize(Box box, double width, double height)
    {
        var bounds = box.Bounds with { Width = width, Height = height };
        return box with { Bounds = bounds, Template = box.Template is null ? null : Template(box.TypeParameters!, bounds) };
    }

    /// <summary>
    /// The dashed box over the top right corner (csd-syntax 3.7): it covers only the edge of the header and starts right of the
    /// middle, so lines still reach the middle of the top and of the right side.
    /// </summary>
    private TemplateBox Template(IReadOnlyList<TypeParameter> parameters, Rect box)
    {
        var lines = parameters.Select(p => p.Constraints is null ? p.Name : $"{p.Name} : {p.Constraints}").ToList();
        var width = Math.Ceiling(lines.Max(measurer.Width) + (2 * _m.Padding) - 1e-9);
        var height = Math.Ceiling((lines.Count * _m.LineHeight) + (_m.Padding / 2) - 1e-9);
        var x = Math.Max(box.X + box.Width + _m.Padding - width, box.X + Math.Ceiling(box.Width / 2) + TemplateGap);
        return new TemplateBox(lines, new Rect(x, box.Y + Math.Floor(_m.Padding / 2) - height, width, height));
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
        if (type.TypeParameters.Count > 0 && !model.File.ShowTemplateBoxes)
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
