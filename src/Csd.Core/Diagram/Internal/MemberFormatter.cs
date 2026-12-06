using Csd.Core.Model;

namespace Csd.Core.Diagram.Internal;

/// <summary>Member lines in UML or C# style (csd-syntax 3.6).</summary>
internal sealed class MemberFormatter(MemberStyleKind style, string typeName)
{
    public string Format(MemberDecl member) => style == MemberStyleKind.CSharp ? CSharp(member) : Uml(member);

    private string Uml(MemberDecl m)
    {
        var v = Symbols.Of(m.Visibility);
        var type = m.Type is null ? "" : Display(m.Type);
        return m.Kind switch
        {
            MemberKind.EnumLiteral => m.Name,
            MemberKind.Field => $"{v} {m.Name} : {type}",
            MemberKind.Property => $"{v} {m.Name} : {type}{(IsReadOnly(m) ? " {readOnly}" : "")}",
            MemberKind.Event => $"{v} «event» {m.Name} : {type}",
            MemberKind.Indexer => $"{v} this[{UmlParameters(m)}] : {type}",
            MemberKind.Constructor => $"{v} {typeName}({UmlParameters(m)})",
            MemberKind.Operator => $"{v} {OperatorName(m.Name)}({UmlParameters(m)}) : {type}",
            MemberKind.ConversionOperator => $"{v} {ConversionKeyword(m.Name)} operator({UmlParameters(m)}) : {type}",
            _ => $"{v} {m.Name}{TypeParameters(m)}({UmlParameters(m)}){(type is "" or "void" ? "" : $" : {type}")}",
        };
    }

    private string CSharp(MemberDecl m)
    {
        var v = Symbols.Of(m.Visibility);
        var type = m.Type is null ? "" : Display(m.Type);
        var accessors = m.Accessors.Count == 0 ? "" : $" {{ {string.Join(" ", m.Accessors.Select(a => a + ";"))} }}";
        return m.Kind switch
        {
            MemberKind.EnumLiteral => m.Name,
            MemberKind.Field => $"{v} {type} {m.Name}",
            MemberKind.Property => $"{v} {type} {m.Name}{accessors}",
            MemberKind.Event => $"{v} event {type} {m.Name}",
            MemberKind.Indexer => $"{v} {type} this[{CSharpParameters(m)}]{accessors}",
            MemberKind.Constructor => $"{v} {typeName}({CSharpParameters(m)})",
            MemberKind.Operator => $"{v} {type} {OperatorName(m.Name)}({CSharpParameters(m)})",
            MemberKind.ConversionOperator => $"{v} {m.Name}({CSharpParameters(m)})",
            _ => $"{v} {type} {m.Name}{TypeParameters(m)}({CSharpParameters(m)})",
        };
    }

    /// <summary>A property without a setter (<c>get</c> or <c>get; init</c>) is <c>{readOnly}</c> (D-30).</summary>
    private static bool IsReadOnly(MemberDecl m) => m.Accessors.Contains("get") && !m.Accessors.Contains("set");

    private static string UmlParameters(MemberDecl m) =>
        string.Join(", ", m.Parameters.Select(p => $"{UmlDirection(p.Modifier)}{p.Name} : {Display(p.Type)}"));

    private static string CSharpParameters(MemberDecl m) =>
        string.Join(", ", m.Parameters.Select(p => $"{(p.Modifier is null ? "" : p.Modifier + " ")}{Display(p.Type)} {p.Name}"));

    /// <summary>UML parameter direction: <c>ref</c> → <c>inout</c>, <c>out</c> → <c>out</c>, <c>in</c> → <c>in</c> (D-31).</summary>
    private static string UmlDirection(string? modifier) => modifier switch
    {
        "ref" => "inout ",
        "out" => "out ",
        "in" or "ref readonly" => "in ",
        _ => "",
    };

    private static string TypeParameters(MemberDecl m) => m.TypeParameters.Count == 0 ? "" : $"<{string.Join(", ", m.TypeParameters)}>";

    private static string OperatorName(string name) => name.StartsWith("operator", StringComparison.Ordinal) ? $"operator {name["operator".Length..].TrimStart()}" : name;

    private static string ConversionKeyword(string name) => name[..name.IndexOf(' ', StringComparison.Ordinal)];

    /// <summary>A type as shown in boxes: as written, with <c>", "</c> between type arguments.</summary>
    public static string Display(TypeRef type)
    {
        var text = type.Name switch
        {
            "[]" => $"{Display(type.Arguments[0])}[{new string(',', type.ArrayRank - 1)}]",
            "(,)" => $"({string.Join(", ", type.Arguments.Select(Display))})",
            "*" => $"{Display(type.Arguments[0])}*",
            _ when type.Arguments.Count > 0 => $"{type.Name}<{string.Join(", ", type.Arguments.Select(Display))}>",
            _ => type.Text.TrimEnd('?'),
        };
        return type.IsNullable ? text + "?" : text;
    }
}
