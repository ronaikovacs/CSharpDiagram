using Csd.Core.Model;

namespace Csd.Core.Diagram;

/// <summary>Where an edge's attributes (<c>From</c>, <c>To</c>, <c>Draw</c>, <c>Label</c>) are written, for Editing.</summary>
/// <param name="EdgeId">The edge id (diagram-contract 3.2).</param>
/// <param name="OwnerId">The type id (type-level and nesting edges) or the member id (member edges) that carries the attributes.</param>
/// <param name="Target">For type-level edges, the target as written in the base list or reference; otherwise null.</param>
public sealed record EdgeOrigin(string EdgeId, string OwnerId, TypeRef? Target);
