namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>initialize</c> (diagram-contract 6.2).</summary>
/// <param name="ProtocolVersion">The protocol version the client speaks, e.g. "0.1".</param>
/// <param name="Client">"vscode", "visualstudio" or "test".</param>
public sealed record InitializeParams(string ProtocolVersion, string Client);
