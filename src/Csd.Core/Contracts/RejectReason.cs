namespace Csd.Core.Contracts;

/// <summary>Why the host rejected a canvas edit (diagram-contract 7.1).</summary>
public enum RejectReason
{
    /// <summary>The document changed since the canvas showed it.</summary>
    Stale,

    /// <summary>The edit could not be applied, for example because the engine answered <c>invalidEdit</c>.</summary>
    Invalid,
}
