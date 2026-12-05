namespace Csd.Core.Contracts;

/// <summary>JSON-RPC error codes of the engine (diagram-contract 9.2).</summary>
public static class ErrorCodes
{
    /// <summary>Protocol version mismatch (<c>initialize</c>).</summary>
    public const int UnsupportedProtocol = -32001;

    /// <summary><c>diagram/edit</c> on text that has no model (syntax errors break the tree).</summary>
    public const int UnreadableText = -32002;

    /// <summary>Unknown id, or an edit that does not apply to the element (diagram-contract 5.2).</summary>
    public const int InvalidEdit = -32003;

    /// <summary>Cancelled with <c>$/cancelRequest</c>.</summary>
    public const int RequestCancelled = -32800;
}
