namespace Csd.Core.Contracts;

/// <summary>Result of <c>initialize</c> (diagram-contract 6.2).</summary>
/// <param name="ProtocolVersion">The protocol version the engine speaks.</param>
/// <param name="EngineVersion">The engine's version.</param>
/// <param name="FormatVersions">The .csd format versions the engine can read, e.g. ["0.1"].</param>
public sealed record InitializeResult(string ProtocolVersion, string EngineVersion, IReadOnlyList<string> FormatVersions);
