using Csd.Core.Contracts;
using Csd.Core.Model;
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
            model.File.Include,
            model.File.Exclude);
    }
}
