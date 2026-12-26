using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;
using Diagnostic = Csd.Core.Contracts.Diagnostic;
using Range = Csd.Core.Contracts.Range;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Diagram.Internal;

/// <summary>Derives the edges of csd-syntax 5 from the model, with their ids (diagram-contract 3.2) and origins.</summary>
internal sealed class EdgeDeriver(CsdModel model, TypeResolver resolver, VisibilityResolver visibility, List<Diagnostic> diagnostics)
{
    public const string DrawWithoutFrom = "CSD0100";
    public const string RouteWithoutEdge = "CSD0101";
    public const string UnknownTarget = "CSD0102";
    public const string DuplicateTarget = "CSD0103";
    public const string NoEdgeOnNestedType = "CSD0105";
    public const string QualifierWithoutKey = "CSD0106";
    public const string QualifierNames = "CSD0107";

    /// <summary>All edges, in file order of their owners: per type its base edges, its nesting edge, its member edges, its dependencies.</summary>
    public List<DerivedEdge> Derive()
    {
        var edges = new List<DerivedEdge>();
        var dependencies = new List<(TypeDecl Type, List<Reference> References)>();
        foreach (var type in model.Types)
        {
            // D-105, D-112: a shown nested type always has its nesting edge.
            if (type.ContainingTypeId is not null)
            {
                foreach (var noEdge in type.Attributes.OfType<A.NoEdge>())
                {
                    Warn(noEdge.Source, NoEdgeOnNestedType, $"'NoEdge' on the nested type '{visibility.DisplayName(type)}' is ignored; its nesting edge is drawn while both types are shown.");
                }
            }

            var visible = !visibility.IsHidden(type);
            var typeEdges = new List<DerivedEdge>();
            if (visible)
            {
                typeEdges.AddRange(BaseEdges(type));
                if (NestingEdge(type) is { } nesting)
                {
                    typeEdges.Add(nesting);
                }
            }

            typeEdges.AddRange(visible ? MemberEdges(type) : []);
            CheckMemberRoutes(type, typeEdges);
            edges.AddRange(typeEdges);
            dependencies.Add((type, References(type)));
        }

        foreach (var (type, references) in dependencies)
        {
            var dependencyEdges = DependencyEdges(type, references, edges);
            ApplyTypeLevelRoutes(type, edges, dependencyEdges, references);
            edges.AddRange(dependencyEdges);
        }

        return [.. edges.Select(WithoutUnanchoredDraw)];
    }

    // --- Generalization, realization (5.1) -------------------------------------------------

    private IEnumerable<DerivedEdge> BaseEdges(TypeDecl type)
    {
        foreach (var baseType in type.BaseTypes)
        {
            if (VisibleTarget(baseType, type) is not { } target)
            {
                continue;
            }

            var kind = target.Kind == TypeKind.Interface && type.Kind != TypeKind.Interface ? EdgeKind.Realization : EdgeKind.Generalization;
            var id = $"{Name(kind)}:{type.Id}->{baseType.Text}";
            yield return new DerivedEdge(id, kind, type.Id, target.Id, new EdgeOrigin(id, type.Id, baseType)) { Binding = Binding(target, baseType) };
        }
    }

    /// <summary>The binding of a generic base type (csd-syntax 5.1); a parameter passed on under its own name is left out.</summary>
    private static IReadOnlyList<string> Binding(TypeDecl target, TypeRef written)
    {
        var bound = target.TypeParameters.Zip(written.Arguments).Where(p => p.First != p.Second.Text).Select(p => $"{p.First} → {p.Second.Text}").ToList();
        return bound.Count switch { 0 => [], 1 => [$"«bind» {bound[0]}"], _ => ["«bind»", .. bound] };
    }

    // --- Nesting (5.4) -----------------------------------------------------------------

    private DerivedEdge? NestingEdge(TypeDecl type)
    {
        if (type.ContainingTypeId is not { } containerId
            || resolver.Find(containerId) is not { } container
            || visibility.IsHidden(container))
        {
            return null;
        }

        var id = $"nesting:{type.Id}";
        return WithRoute(new DerivedEdge(id, EdgeKind.Nesting, container.Id, type.Id, new EdgeOrigin(id, type.Id, null)), type.Attributes);
    }

    // --- Associations (4.3, 5.1, 5.2) -----------------------------------------------------

    private IEnumerable<DerivedEdge> MemberEdges(TypeDecl type)
    {
        foreach (var member in type.Members)
        {
            if (AssociationTarget(type, member) is not var (target, unwrapped))
            {
                continue;
            }

            var kindAttribute = member.Attributes.LastOrDefault(a => a is A.EdgeKind or A.NoEdge) as A.EdgeKind;
            var kind = kindAttribute?.Kind switch
            {
                AssociationKind.Aggregation => EdgeKind.Aggregation,
                AssociationKind.Composition => EdgeKind.Composition,
                _ => EdgeKind.Association,
            };
            var id = $"{Name(kind)}:{member.Id}";
            var edge = new DerivedEdge(id, kind, type.Id, target.Id, new EdgeOrigin(id, member.Id, null))
            {
                Member = member.Id,
                // D-186: a derived 1 is not drawn; an explicit one is drawn as written.
                Multiplicity = kindAttribute?.Multiplicity ?? (unwrapped.Multiplicity == "1" ? null : unwrapped.Multiplicity),
                OwnerMultiplicity = kindAttribute?.OwnerMultiplicity,
                Qualifiers = unwrapped.Key is { } key ? Qualifiers(key, member) : [],
                RoleName = $"{Symbols.Of(member.Visibility)} {MemberFormatter.Shown(member)}",
                RoleUnderline = member.IsStatic,
                Label = member.Attributes.OfType<A.Label>().LastOrDefault(),
            };
            yield return WithRoute(edge, member.Attributes);
        }
    }

    /// <summary>The declared, visible target of a field or property drawn as an edge; null if the member is listed in the box (3.6).</summary>
    public (TypeDecl Target, Unwrapped Unwrapped)? AssociationTarget(TypeDecl type, MemberDecl member) => AssociationTarget(type, member, ignoreNoEdge: false);

    /// <summary>True if the member is listed in the box only because of <c>NoEdge</c> (D-90).</summary>
    public bool ListedForNoEdge(TypeDecl type, MemberDecl member) =>
        AssociationTarget(type, member) is null && AssociationTarget(type, member, ignoreNoEdge: true) is not null;

    private (TypeDecl Target, Unwrapped Unwrapped)? AssociationTarget(TypeDecl type, MemberDecl member, bool ignoreNoEdge)
    {
        if (member.Kind is not (MemberKind.Field or MemberKind.Property)
            || member.Type is null
            || visibility.IsHidden(type)
            || visibility.IsHidden(member)
            || (!ignoreNoEdge && member.Attributes.LastOrDefault(a => a is A.EdgeKind or A.NoEdge) is A.NoEdge))
        {
            return null;
        }

        var unwrapped = TypeShapes.Unwrap(member.Type);
        return VisibleTarget(unwrapped.Target, type) is { } target ? (target, unwrapped) : null;
    }

    // --- Dependencies (5.3) ----------------------------------------------------------------

    /// <summary>
    /// A reference that may create a dependency: whether the hierarchical settings show it, and whether its type and
    /// member are visible. Hidden references still count as known targets for type-level routes (4.4).
    /// </summary>
    private sealed record Reference(TypeRef Type, TypeDecl? Target, bool Shown, bool Visible);

    private List<Reference> References(TypeDecl type)
    {
        var result = new List<Reference>();

        var typeVisible = !visibility.IsHidden(type);

        void Add(TypeRef written, DependencySource source, MemberDecl? member, ParameterDecl? parameter)
        {
            var visible = typeVisible && (member is null || !visibility.IsHidden(member));
            foreach (var referenced in TypeShapes.Referenced(written))
            {
                var target = resolver.Resolve(referenced, type) is { } id ? resolver.Find(id) : null;
                result.Add(new Reference(referenced, target, Shown(type, source, member, parameter), visible));
            }
        }

        foreach (var constraint in type.Constraints)
        {
            constraint.Types.ToList().ForEach(t => Add(t, DependencySource.GenericConstraint, null, null));
        }

        foreach (var baseType in type.BaseTypes)
        {
            baseType.Arguments.ToList().ForEach(t => Add(t, DependencySource.BaseTypeArgument, null, null));
        }

        foreach (var member in type.Members)
        {
            switch (member.Kind)
            {
                case MemberKind.Event when member.Type is not null:
                    Add(member.Type, DependencySource.EventType, member, null);
                    break;
                case MemberKind.Constructor:
                    member.Parameters.ToList().ForEach(p => Add(p.Type, DependencySource.ConstructorParameter, member, p));
                    break;
                case MemberKind.Method or MemberKind.Indexer or MemberKind.Operator or MemberKind.ConversionOperator:
                    member.Parameters.ToList().ForEach(p => Add(p.Type, DependencySource.Parameter, member, p));
                    if (member.Type is not null)
                    {
                        Add(member.Type, DependencySource.ReturnType, member, null);
                    }

                    member.Constraints.SelectMany(c => c.Types).ToList().ForEach(t => Add(t, DependencySource.GenericConstraint, member, null));
                    break;
                default:
                    break;
            }
        }

        return result;
    }

    /// <summary>The nearest setting that covers <paramref name="source"/>: parameter, member, type, containing types, file; hidden by default.</summary>
    private bool Shown(TypeDecl type, DependencySource source, MemberDecl? member, ParameterDecl? parameter)
    {
        var levels = new List<IReadOnlyList<A>>();
        if (parameter is not null)
        {
            levels.Add(parameter.Attributes);
        }

        if (member is not null)
        {
            levels.Add(member.Attributes);
        }

        for (var current = type; current is not null; current = current.ContainingTypeId is null ? null : resolver.Find(current.ContainingTypeId))
        {
            levels.Add(current.Attributes);
        }

        levels.Add(model.File.Attributes);
        foreach (var attributes in levels)
        {
            var setting = attributes.LastOrDefault(a => a switch
            {
                A.ShowDependencies show => show.Sources.HasFlag(source),
                A.HideDependencies hide => hide.Sources.HasFlag(source),
                _ => false,
            });
            if (setting is not null)
            {
                return setting is A.ShowDependencies;
            }
        }

        return false;
    }

    private List<DerivedEdge> DependencyEdges(TypeDecl type, List<Reference> references, List<DerivedEdge> drawn)
    {
        var result = new List<DerivedEdge>();
        foreach (var group in references.Where(r => r.Target is not null && r.Shown && r.Visible).GroupBy(r => r.Target!.Id))
        {
            var target = group.First().Target!;
            if (target.Id == type.Id
                || visibility.IsHidden(type)
                || visibility.IsHidden(target)
                || drawn.Any(e => e.Kind != EdgeKind.Dependency && ((e.Source == type.Id && e.Target == target.Id) || (e.Kind == EdgeKind.Nesting && e.Source == target.Id && e.Target == type.Id))))
            {
                continue;
            }

            var written = group.First().Type;
            var id = $"dependency:{type.Id}->{written.Text}";
            result.Add(new DerivedEdge(id, EdgeKind.Dependency, type.Id, target.Id, new EdgeOrigin(id, type.Id, written)));
        }

        return result;
    }

    // --- Route attributes (4.3, 4.4, 4.7) ------------------------------------------------------

    /// <summary>Type-level <c>Draw&lt;T&gt;</c>, <c>From&lt;T&gt;</c>, <c>To&lt;T&gt;</c>: matched to base or dependency targets; CSD0102, CSD0103.</summary>
    private void ApplyTypeLevelRoutes(TypeDecl type, List<DerivedEdge> edges, List<DerivedEdge> dependencyEdges, List<Reference> references)
    {
        var targeted = type.Attributes.Where(a => a is A.Draw { Target: not null } or A.From { Target: not null } or A.To { Target: not null }).ToList();
        var seen = new HashSet<(string Kind, string Target)>();
        foreach (var attribute in targeted)
        {
            var written = attribute switch
            {
                A.Draw d => d.Target!,
                A.From f => f.Target!,
                _ => ((A.To)attribute).Target!,
            };
            var key = Key(written, type);
            var isBase = type.BaseTypes.Any(b => Key(b, type) == key);
            var isDependency = references.Any(r => r.Target is not null && Key(r.Type, type) == key);
            if (!isBase && !isDependency)
            {
                Warn(attribute.Source, UnknownTarget, $"'{written.Text}' is neither a base type nor a dependency target of '{visibility.DisplayName(type)}'; ignored.");
                continue;
            }

            if (!seen.Add((attribute.GetType().Name, key)))
            {
                Warn(attribute.Source, DuplicateTarget, $"A second '{attribute.GetType().Name}' for '{written.Text}'; the last one wins.");
            }

            ApplyTo(edges, type, key, attribute);
            ApplyToDependency(dependencyEdges, type, written, attribute);
        }
    }

    /// <summary>Base edges: the attribute's key must equal the base type's key.</summary>
    private void ApplyTo(List<DerivedEdge> edges, TypeDecl type, string key, A attribute)
    {
        for (var i = 0; i < edges.Count; i++)
        {
            var edge = edges[i];
            if (edge.Kind != EdgeKind.Dependency && edge.Source == type.Id && edge.Origin.OwnerId == type.Id && edge.Origin.Target is { } target && Key(target, type) == key)
            {
                edges[i] = With(edge, attribute);
            }
        }
    }

    /// <summary>Dependency edges: one per pair of types (5.3), so the attribute matches by the declared target type.</summary>
    private void ApplyToDependency(List<DerivedEdge> edges, TypeDecl type, TypeRef written, A attribute)
    {
        var targetId = resolver.Resolve(written, type);
        for (var i = 0; i < edges.Count; i++)
        {
            if (edges[i].Target == targetId)
            {
                edges[i] = With(edges[i], attribute);
            }
        }
    }

    private static DerivedEdge With(DerivedEdge edge, A attribute) => attribute switch
    {
        A.Draw draw => edge with { Draw = draw },
        A.From from => edge with { From = from },
        A.To to => edge with { To = to },
        _ => edge,
    };

    /// <summary>
    /// Structural key of a type reference (4.4 <i>Matching</i>): the declared id when it resolves, with the keys of its
    /// type arguments (so <c>IRepository&lt;Order&gt;</c> and <c>IRepository&lt;Customer&gt;</c> differ); the normalized text otherwise.
    /// </summary>
    private string Key(TypeRef type, TypeDecl context) =>
        resolver.Resolve(type, context) is { } id
            ? type.Arguments.Count == 0 ? id : $"{id}<{string.Join(",", type.Arguments.Select(a => Key(a, context)))}>"
            : type.Arguments.Count == 0 || type.Name is "[]" or "(,)" or "*" ? type.Text : $"{type.Name}<{string.Join(",", type.Arguments.Select(a => Key(a, context)))}>";

    /// <summary>Member-form <c>Draw</c>, <c>From</c>, <c>To</c>, <c>Label</c> on a member or nested type that has no edge: CSD0101.</summary>
    private void CheckMemberRoutes(TypeDecl type, List<DerivedEdge> typeEdges)
    {
        if (visibility.IsHidden(type))
        {
            return;
        }

        var owners = typeEdges.Select(e => e.Origin.OwnerId).ToHashSet(StringComparer.Ordinal);
        foreach (var member in type.Members.Where(m => !visibility.IsHidden(m) && !owners.Contains(m.Id)))
        {
            WarnRoutes(member.Attributes, $"'{member.Name}' has no edge");
        }

        foreach (var member in type.Members.Where(m => !visibility.IsHidden(m)))
        {
            CheckQualifier(member);
        }

        if (type.ContainingTypeId is not null && !typeEdges.Any(e => e.Kind == EdgeKind.Nesting))
        {
            WarnRoutes(type.Attributes, $"'{visibility.DisplayName(type)}' has no nesting edge");
        }
    }

    /// <summary>The qualifiers of a key (csd-syntax 5.1), with names from the tuple, then from <c>Qualifier</c>.</summary>
    private static List<QualifierPart> Qualifiers(TypeRef key, MemberDecl member)
    {
        var parts = TypeShapes.KeyParts(key);
        var names = member.Attributes.OfType<A.Qualifier>().LastOrDefault()?.Names;
        return [.. parts.Select((part, i) =>
            new QualifierPart(part.Type.Text, part.Name ?? (names?.Count == parts.Count && !parts.Any(p => p.Name == names[i]) ? names[i] : null)))];
    }

    /// <summary><c>Qualifier</c> on a member without a key (CSD0106), or with names that do not fit it (CSD0107).</summary>
    private void CheckQualifier(MemberDecl member)
    {
        if (member.Attributes.OfType<A.Qualifier>().LastOrDefault() is not { } qualifier)
        {
            return;
        }

        if (member.Type is null || TypeShapes.Unwrap(member.Type).Key is not { } key)
        {
            Warn(qualifier.Source, QualifierWithoutKey, $"'{member.Name}' has no key (a dictionary or ILookup); 'Qualifier' is ignored.");
            return;
        }

        var parts = TypeShapes.KeyParts(key);
        if (parts.Count != qualifier.Names.Count)
        {
            Warn(qualifier.Source, QualifierNames, $"The key of '{member.Name}' has {parts.Count} part{(parts.Count == 1 ? "" : "s")}, but 'Qualifier' gives {qualifier.Names.Count} name{(qualifier.Names.Count == 1 ? "" : "s")}; ignored.");
            return;
        }

        foreach (var (part, name) in parts.Zip(qualifier.Names).Where(p => p.First.Name is { } written && written != p.Second))
        {
            Warn(qualifier.Source, QualifierNames, $"The key of '{member.Name}' already names this part '{part.Name}'; '{name}' is ignored.");
        }

        foreach (var (_, name) in parts.Zip(qualifier.Names).Where(p => p.First.Name is null && parts.Any(other => other.Name == p.Second)))
        {
            Warn(qualifier.Source, QualifierNames, $"The key of '{member.Name}' already has a part named '{name}'; the name is ignored.");
        }
    }

    private void WarnRoutes(IReadOnlyList<A> attributes, string reason)
    {
        foreach (var attribute in attributes.Where(a => a is A.Draw { Target: null } or A.From { Target: null } or A.To { Target: null } or A.Label))
        {
            Warn(attribute.Source, RouteWithoutEdge, $"{reason}; '{attribute.GetType().Name}' is ignored.");
        }
    }

    private static DerivedEdge WithRoute(DerivedEdge edge, IReadOnlyList<A> attributes) => edge with
    {
        From = attributes.OfType<A.From>().LastOrDefault(a => a.Target is null),
        To = attributes.OfType<A.To>().LastOrDefault(a => a.Target is null),
        Draw = attributes.OfType<A.Draw>().LastOrDefault(a => a.Target is null),
    };

    /// <summary><c>Draw</c> needs a <c>From</c> for the same edge (4.7): CSD0100, the path is ignored.</summary>
    private DerivedEdge WithoutUnanchoredDraw(DerivedEdge edge)
    {
        if (edge is { Draw: { } draw, From: null })
        {
            Warn(draw.Source, DrawWithoutFrom, "'Draw' needs a 'From' for the same edge; the path is ignored and the edge is routed automatically.");
            return edge with { Draw = null };
        }

        return edge;
    }

    private TypeDecl? VisibleTarget(TypeRef reference, TypeDecl context) =>
        resolver.Resolve(reference, context) is { } id && resolver.Find(id) is { } target && !visibility.IsHidden(target) ? target : null;

    private static string Name(EdgeKind kind) => kind switch
    {
        EdgeKind.Generalization => "generalization",
        EdgeKind.Realization => "realization",
        EdgeKind.Association => "association",
        EdgeKind.Aggregation => "aggregation",
        EdgeKind.Composition => "composition",
        EdgeKind.Dependency => "dependency",
        _ => "nesting",
    };

    private void Warn(Range range, string code, string message) =>
        diagnostics.Add(new Diagnostic(range, DiagnosticSeverity.Warning, code, message));
}
