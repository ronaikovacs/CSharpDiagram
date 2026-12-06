namespace Csd.Core.Model;

/// <summary>Accessibility of a type or member, with C# defaults applied (csd-syntax 3.3).</summary>
public enum Visibility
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
