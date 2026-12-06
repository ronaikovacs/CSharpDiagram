namespace Csd.Core.Model;

/// <summary>How members are written inside boxes (csd-syntax 3.6).</summary>
public enum MemberStyleKind
{
    /// <summary>UML style, e.g. <c>+ Name : string</c> (default).</summary>
    Uml,

    /// <summary>C# style, e.g. <c>+ string Name { get; set; }</c>.</summary>
    CSharp,
}
