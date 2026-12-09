namespace Csd.Core.Contracts;

/// <summary>The C# accessibility of a type or member, as written or by C# default (diagram-contract 4.1).</summary>
public enum Access
{
    /// <summary><c>public</c>.</summary>
    Public,

    /// <summary><c>private</c>.</summary>
    Private,

    /// <summary><c>protected</c>.</summary>
    Protected,

    /// <summary><c>internal</c>.</summary>
    Internal,

    /// <summary><c>protected internal</c>.</summary>
    ProtectedInternal,

    /// <summary><c>private protected</c>.</summary>
    PrivateProtected,
}
