namespace Csd.Core.Contracts;

/// <summary>A hidden type or member, for a "show hidden elements" menu (diagram-contract 4.3).</summary>
/// <param name="Id">Type or member id.</param>
/// <param name="Name">Display name, e.g. "Order.Snapshot".</param>
public sealed record HiddenElement(string Id, string Name);
