using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Diagram.Internal;

/// <summary>What the canvas needs to show the current settings, access and kinds (diagram-contract 4, phase 11).</summary>
internal static class AuthoringState
{
    private static readonly (DependencySource Flag, DependencySourceKind Kind)[] Sources =
    [
        (DependencySource.Parameter, DependencySourceKind.Parameter),
        (DependencySource.ReturnType, DependencySourceKind.ReturnType),
        (DependencySource.ConstructorParameter, DependencySourceKind.ConstructorParameter),
        (DependencySource.GenericConstraint, DependencySourceKind.GenericConstraint),
        (DependencySource.BaseTypeArgument, DependencySourceKind.BaseTypeArgument),
        (DependencySource.EventType, DependencySourceKind.EventType),
    ];

    public static Access ToAccess(Visibility visibility) => visibility switch
    {
        Visibility.Public => Access.Public,
        Visibility.Private => Access.Private,
        Visibility.Protected => Access.Protected,
        Visibility.Internal => Access.Internal,
        Visibility.ProtectedInternal => Access.ProtectedInternal,
        _ => Access.PrivateProtected,
    };

    /// <summary>The kind as offered by the Kind menu; null for enums and delegates (D-103).</summary>
    public static TypeShape? Shape(TypeDecl type) => type.Kind switch
    {
        TypeKind.Class when type.IsStatic => TypeShape.StaticClass,
        TypeKind.Class when type.IsAbstract => TypeShape.AbstractClass,
        TypeKind.Class => TypeShape.Class,
        TypeKind.Interface => TypeShape.Interface,
        TypeKind.Struct => TypeShape.Struct,
        TypeKind.Record => TypeShape.Record,
        TypeKind.RecordStruct => TypeShape.RecordStruct,
        _ => null,
    };

    /// <summary>The file settings; file-level dependency attributes are applied in file order, starting from none (csd-syntax 5.3).</summary>
    public static DiagramSettings Settings(CsdModel model)
    {
        var shown = DependencySource.None;
        foreach (var attribute in model.File.Attributes)
        {
            shown = attribute switch
            {
                A.ShowDependencies s => shown | s.Sources,
                A.HideDependencies h => shown & ~h.Sources,
                _ => shown,
            };
        }

        static bool HasDependencyAttribute(IEnumerable<DiagramAttribute> attributes) => attributes.Any(a => a is A.ShowDependencies or A.HideDependencies);
        var scoped = model.Types.Any(t => HasDependencyAttribute(t.Attributes)
            || t.Members.Any(m => HasDependencyAttribute(m.Attributes) || m.Parameters.Any(p => HasDependencyAttribute(p.Attributes))));
        return new DiagramSettings(
            model.File.MemberStyle == MemberStyleKind.CSharp ? MemberStyle.CSharp : MemberStyle.Uml,
            [.. Sources.Where(s => shown.HasFlag(s.Flag)).Select(s => s.Kind)],
            scoped,
            model.File.ShowTemplateBoxes,
            model.File.Include,
            model.File.Exclude);
    }

    /// <summary>The type parameters with their constraints as written; the first part that has constraints for one counts. Null when not generic.</summary>
    public static IReadOnlyList<TypeParameter>? TypeParameters(TypeDecl type)
    {
        var clauses = type.Parts.SelectMany(p => p switch
        {
            TypeDeclarationSyntax t => t.ConstraintClauses,
            DelegateDeclarationSyntax d => d.ConstraintClauses,
            _ => default,
        }).ToLookup(c => c.Name.Identifier.ValueText, c => string.Join(", ", c.Constraints.Select(x => string.Join(' ', x.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))));
        return type.TypeParameters.Count == 0 ? null : [.. type.TypeParameters.Select(p => new TypeParameter(p, clauses[p].FirstOrDefault()))];
    }

    /// <summary>The member kinds <c>addMember</c> accepts for the type (diagram-contract 4.1, D-146); null for delegates.</summary>
    public static IReadOnlyList<MemberSpecKind>? MemberKinds(TypeDecl type) => type.Kind switch
    {
        TypeKind.Enum => [MemberSpecKind.Literal],
        TypeKind.Delegate => null,
        TypeKind.Interface => [MemberSpecKind.Property, MemberSpecKind.Method, MemberSpecKind.Event],
        _ when type.IsStatic => [MemberSpecKind.Field, MemberSpecKind.Property, MemberSpecKind.Method, MemberSpecKind.Event],
        _ => [MemberSpecKind.Field, MemberSpecKind.Property, MemberSpecKind.Constructor, MemberSpecKind.Method, MemberSpecKind.Event],
    };

    /// <summary>
    /// The member as the member form shows it (diagram-contract 4.1); null where <c>editMember</c> / <c>deleteMember</c> do not apply:
    /// synthesized members, record parameters, explicit interface implementations, partial members, static constructors, operators and indexers (D-159, D-161, D-184).
    /// </summary>
    public static MemberSpec? Spec(MemberDecl member, TypeDecl owner)
    {
        var kind = member.Kind switch
        {
            MemberKind.Field => MemberSpecKind.Field,
            MemberKind.Property => MemberSpecKind.Property,
            MemberKind.Method => MemberSpecKind.Method,
            MemberKind.Event => MemberSpecKind.Event,
            MemberKind.EnumLiteral => MemberSpecKind.Literal,
            MemberKind.Constructor when !member.IsStatic => MemberSpecKind.Constructor,
            _ => (MemberSpecKind?)null,
        };
        if (kind is not { } k || member.IsSynthesized || member.Name.Contains('.', StringComparison.Ordinal) || member.Modifiers.Contains("partial"))
        {
            return null;
        }

        var modifiers = member.Modifiers;
        // `abstract override` keeps override; interface members are implicitly abstract or virtual (D-162).
        var modifier = owner.Kind == TypeKind.Interface || k == MemberSpecKind.Constructor ? null
            : modifiers.Contains("override") ? MemberModifier.Override
            : modifiers.Contains("abstract") ? MemberModifier.Abstract
            : modifiers.Contains("virtual") ? MemberModifier.Virtual
            : (MemberModifier?)null;
        return new MemberSpec(
            k,
            member.Name,
            ToAccess(member.Visibility),
            k is MemberSpecKind.Literal or MemberSpecKind.Constructor ? null : member.Type?.Text ?? "void",
            k is MemberSpecKind.Field or MemberSpecKind.Property && member.Type is { } type ? Multiplicity(type) : null,
            member.IsStatic ? true : null,
            modifier,
            k == MemberSpecKind.Field && modifiers.Contains("readonly") ? true : null,
            k == MemberSpecKind.Property ? Accessors(member.Accessors) : null,
            k is MemberSpecKind.Method or MemberSpecKind.Constructor ? [.. member.Parameters.Select(p => new ParameterSpec(p.Name, p.Type.Text))] : null);
    }

    /// <summary>Type names declared or used in the file, sorted, for the member form's type picker (D-147).</summary>
    public static IReadOnlyList<string> TypeNames(CsdModel model)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var type in model.Types)
        {
            names.Add(type.Name);
            foreach (var member in type.Members)
            {
                var typeParameters = type.TypeParameters.Concat(member.TypeParameters).ToHashSet(StringComparer.Ordinal);
                foreach (var used in member.Parameters.Select(p => p.Type).Append(member.Type).OfType<TypeRef>().SelectMany(TypeShapes.Referenced))
                {
                    if (!typeParameters.Contains(used.Text))
                    {
                        names.Add(used.Text);
                    }
                }
            }
        }

        names.Remove("void");
        return [.. names];
    }

    private static Multiplicity? Multiplicity(TypeRef type)
    {
        var unwrapped = TypeShapes.Unwrap(type);
        return unwrapped.Key is not null ? null : unwrapped.Multiplicity switch
        {
            "1" => Contracts.Multiplicity.One,
            "0..1" => Contracts.Multiplicity.ZeroOrOne,
            _ => Contracts.Multiplicity.Many,
        };
    }

    private static PropertyAccessors Accessors(IReadOnlyList<string> accessors) =>
        accessors.Contains("init") ? PropertyAccessors.GetInit : accessors.Contains("set") ? PropertyAccessors.GetSet : PropertyAccessors.Get;
}
