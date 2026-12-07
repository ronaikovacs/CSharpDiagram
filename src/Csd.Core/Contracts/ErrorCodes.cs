namespace Csd.Core.Contracts;

/// <summary>
/// JSON-RPC error codes of the engine (diagram-contract 9.2). From -32010 on: StreamJsonRpc uses -32000..-32004 for its
/// own errors, so a .NET host would misread lower codes (P-02).
/// </summary>
public static class ErrorCodes
{
    /// <summary>Protocol version mismatch (<c>initialize</c>).</summary>
    public const int UnsupportedProtocol = -32010;

    /// <summary><c>diagram/edit</c>, <c>csd/addTypes</c> or <c>csd/update</c> on text that has no model (syntax errors break the tree).</summary>
    public const int UnreadableText = -32011;

    /// <summary>Unknown id, or an edit that does not apply to the element (diagram-contract 5.2).</summary>
    public const int InvalidEdit = -32012;

    /// <summary>Cancelled with <c>$/cancelRequest</c>.</summary>
    public const int RequestCancelled = -32800;
}
