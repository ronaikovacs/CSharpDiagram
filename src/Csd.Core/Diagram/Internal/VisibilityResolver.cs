using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Diagram.Internal;

/// <summary>Hierarchical <c>Hide</c> / <c>Show</c> (csd-syntax 4.5): the nearest explicit setting wins.</summary>
internal sealed class VisibilityResolver
{
    public const string ShowInHiddenType = "CSD0104";

    private readonly CsdModel _model;
    private readonly Dictionary<string, TypeDecl> _types;
    private readonly Dictionary<string, bool> _typeHidden = new(StringComparer.Ordinal);
    private readonly HashSet<string> _memberHidden = new(StringComparer.Ordinal);

    public VisibilityResolver(CsdModel model, List<Diagnostic> diagnostics)
    {
        _model = model;
        _types = model.Types.ToDictionary(t => t.Id, StringComparer.Ordinal);
        foreach (var type in model.Types)
        {
            TypeHidden(type, _types);
        }

        foreach (var type in model.Types)
        {
            var typeHidden = _typeHidden[type.Id];
            foreach (var member in type.Members)
            {
                var own = Own(member.Attributes);
                if (typeHidden && own is A.Show show)
                {
                    diagnostics.Add(new Diagnostic(
                        show.Source,
                        DiagnosticSeverity.Warning,
                        ShowInHiddenType,
                        $"'Show' on a member of the hidden type '{DisplayName(type)}' has nothing to be drawn in; ignored."));
                }

                if (typeHidden || own is A.Hide)
                {
                    _memberHidden.Add(member.Id);
                }
            }
        }
    }

    public bool IsHidden(TypeDecl type) => _typeHidden[type.Id];

    public bool IsHidden(MemberDecl member) => _memberHidden.Contains(member.Id);

    /// <summary>Hidden types, and hidden members of visible types, in file order (diagram-contract 4.3).</summary>
    public IReadOnlyList<HiddenElement> HiddenElements()
    {
        var result = new List<HiddenElement>();
        foreach (var type in _model.Types)
        {
            if (IsHidden(type))
            {
                result.Add(new HiddenElement(type.Id, DisplayName(type)));
                continue;
            }

            result.AddRange(type.Members.Where(IsHidden).Select(m => new HiddenElement(m.Id, $"{DisplayName(type)}.{MemberName(m)}")));
        }

        return result;
    }

    /// <summary>A member as named in the "Show …" menu: short name (csd-syntax 3.6); methods with type parameters and parameter types, so overloads differ.</summary>
    private static string MemberName(MemberDecl member) => member.Kind == MemberKind.Method
        ? $"{MemberFormatter.Shown(member)}{(member.TypeParameters.Count == 0 ? "" : $"<{string.Join(", ", member.TypeParameters)}>")}({string.Join(", ", member.Parameters.Select(p => p.Type.Text))})"
        : MemberFormatter.Shown(member);

    /// <summary>The type name with its containing types, without namespace and generic arity (<c>Order.Snapshot</c>).</summary>
    public string DisplayName(TypeDecl type)
    {
        var name = type.Name;
        for (var container = Container(type); container is not null; container = Container(container))
        {
            name = $"{container.Name}.{name}";
        }

        return name;
    }

    private TypeDecl? Container(TypeDecl type) => type.ContainingTypeId is null ? null : _types.GetValueOrDefault(type.ContainingTypeId);

    private bool TypeHidden(TypeDecl type, Dictionary<string, TypeDecl> types)
    {
        if (_typeHidden.TryGetValue(type.Id, out var known))
        {
            return known;
        }

        var hidden = Own(type.Attributes) switch
        {
            A.Hide => true,
            A.Show => false,
            _ => type.ContainingTypeId is not null && types.TryGetValue(type.ContainingTypeId, out var container) && TypeHidden(container, types),
        };
        _typeHidden[type.Id] = hidden;
        return hidden;
    }

    /// <summary>The element's own setting: the last of its <c>Hide</c> / <c>Show</c> attributes, or null.</summary>
    private static A? Own(IReadOnlyList<A> attributes) => attributes.LastOrDefault(a => a is A.Hide or A.Show);
}
