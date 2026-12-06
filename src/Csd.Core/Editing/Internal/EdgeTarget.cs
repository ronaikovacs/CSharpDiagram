using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// Where an edge's attributes live (csd-syntax 4.6 *Which end is which*): on the member (member edges), on the nested
/// type (nesting edges), or on the owning type with a target (type-level edges, generic or string form).
/// </summary>
internal sealed record EdgeTarget(Edge Edge, EdgeOrigin Origin, Owner Owner, TypeRef? Target)
{
    public bool IsMemberEdge => Edge.Kind is EdgeKind.Association or EdgeKind.Aggregation or EdgeKind.Composition;

    public static EdgeTarget Of(EditContext c, string edgeId)
    {
        var index = c.Diagram.Model.Edges.ToList().FindIndex(e => e.Id == edgeId);
        if (index < 0)
        {
            throw EditFailure.Invalid($"Unknown edge '{edgeId}'.");
        }

        var (edge, origin) = (c.Diagram.Model.Edges[index], c.Diagram.Origins[index]);
        Owner owner = edge.Member is { } member
            ? new Owner.Member(member[..member.IndexOf("::", StringComparison.Ordinal)], member)
            : new Owner.Type(origin.OwnerId);
        return new EdgeTarget(edge, origin, owner, origin.Target);
    }

    /// <summary>True if <paramref name="attribute"/> is this edge's <typeparamref name="T"/> (same target for type-level edges, D-41).</summary>
    public bool Is<T>(A attribute)
        where T : A => attribute is T && Matches(TargetOf(attribute));

    /// <summary>The name and type argument to write: <c>From&lt;T&gt;(…)</c> or <c>From("T", …)</c> per the setting.</summary>
    public (string? TypeArgument, string Prefix) Form(EditSettings settings) => Target is null
        ? (null, "")
        : settings.TypeLevelEdgeForm == TypeLevelEdgeForm.Generic ? (Target.Text, "") : (null, $"{AttributeWriter.Literal(Target.Text)}, ");

    private bool Matches(TypeRef? written)
    {
        if (Target is null || written is null)
        {
            return Target is null && written is null;
        }

        return Same(written, Target);
    }

    /// <summary>Same text, or same simple name with the same type arguments, recursively (<c>N.IRepo&lt;Order&gt;</c> = <c>IRepo&lt;Order&gt;</c> ≠ <c>IRepo&lt;Customer&gt;</c>).</summary>
    private static bool Same(TypeRef a, TypeRef b) =>
        Normalize(a.Text) == Normalize(b.Text)
        || (Simple(a.Name) == Simple(b.Name) && a.Arguments.Count == b.Arguments.Count && a.Arguments.Zip(b.Arguments).All(p => Same(p.First, p.Second)));

    private static TypeRef? TargetOf(A attribute) => attribute switch
    {
        A.From f => f.Target,
        A.To t => t.Target,
        A.Draw d => d.Target,
        _ => null,
    };

    private static string Normalize(string text) => string.Concat(text.Where(c => !char.IsWhiteSpace(c)));

    private static string Simple(string name) => name[(name.LastIndexOf('.') + 1)..];
}
