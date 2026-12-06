using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>UML visibility symbols (csd-syntax 3.3).</summary>
internal static class Symbols
{
    public static string Of(Visibility visibility) => visibility switch
    {
        Visibility.Public => "+",
        Visibility.Private => "-",
        Visibility.Internal => "~",
        _ => "#",
    };
}
