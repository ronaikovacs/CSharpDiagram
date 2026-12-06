using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model.Internal;

/// <summary>Thrown while binding arguments; becomes CSD0006 and an <see cref="DiagramAttribute.Invalid"/>.</summary>
internal sealed class InvalidArgumentsException(string reason) : Exception(reason);

/// <summary>Binds the arguments of one attribute to parameters by position or by name (<c>name:</c>), and reads constant values.</summary>
internal sealed class AttributeArguments
{
    private readonly List<ExpressionSyntax> _positional = [];
    private readonly Dictionary<string, ExpressionSyntax> _named = new(StringComparer.Ordinal);
    private readonly HashSet<string> _used = new(StringComparer.Ordinal);

    public AttributeArguments(AttributeSyntax attribute)
    {
        foreach (var argument in attribute.ArgumentList?.Arguments ?? default)
        {
            if (argument.NameEquals is not null)
            {
                throw new InvalidArgumentsException($"property assignment '{argument.NameEquals.Name.Identifier.ValueText} =' is not supported");
            }

            if (argument.NameColon is { } nameColon)
            {
                if (!_named.TryAdd(nameColon.Name.Identifier.ValueText, argument.Expression))
                {
                    throw new InvalidArgumentsException($"'{nameColon.Name.Identifier.ValueText}' is given twice");
                }
            }
            else if (_named.Count > 0)
            {
                throw new InvalidArgumentsException("a positional argument follows a named one");
            }
            else
            {
                _positional.Add(argument.Expression);
            }
        }
    }

    public ExpressionSyntax? First => _positional.Count > 0 ? _positional[0] : null;

    public bool HasNamed(string name) => _named.ContainsKey(name);

    /// <summary>The argument for parameter <paramref name="name"/> at <paramref name="index"/>, or null if not given.</summary>
    public ExpressionSyntax? Get(int index, string name)
    {
        _used.Add(name);
        var byPosition = index < _positional.Count ? _positional[index] : null;
        var byName = _named.GetValueOrDefault(name);
        if (byPosition is not null && byName is not null)
        {
            throw new InvalidArgumentsException($"'{name}' is given twice");
        }

        return byPosition ?? byName;
    }

    public ExpressionSyntax Required(int index, string name) =>
        Get(index, name) ?? throw new InvalidArgumentsException($"'{name}' is missing");

    /// <summary>The positional arguments from <paramref name="index"/> on (a <c>params</c> parameter).</summary>
    public IReadOnlyList<ExpressionSyntax> Rest(int index, string name)
    {
        if (_named.ContainsKey(name))
        {
            throw new InvalidArgumentsException($"'{name}' must be given by position");
        }

        _used.Add(name);
        return index < _positional.Count ? _positional[index..] : [];
    }

    /// <summary>Fails if there are more positional arguments than <paramref name="count"/> or unknown names.</summary>
    public void End(int count)
    {
        if (_positional.Count > count)
        {
            throw new InvalidArgumentsException(count == 0 ? "takes no arguments" : $"takes at most {count} arguments");
        }

        var unknown = _named.Keys.FirstOrDefault(n => !_used.Contains(n));
        if (unknown is not null)
        {
            throw new InvalidArgumentsException($"has no parameter '{unknown}'");
        }
    }

    public static bool IsStringOrNameof(ExpressionSyntax? expression) =>
        expression is LiteralExpressionSyntax { RawKind: (int)SyntaxKind.StringLiteralExpression } || NameofArgument(expression) is not null;

    public static string String(ExpressionSyntax expression) => expression switch
    {
        LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression) => literal.Token.ValueText,
        _ => throw new InvalidArgumentsException($"'{Text.Normalize(expression.ToString())}' is not a string literal"),
    };

    public static string? NullableString(ExpressionSyntax? expression) => expression switch
    {
        null => null,
        LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NullLiteralExpression) || literal.IsKind(SyntaxKind.DefaultLiteralExpression) => null,
        _ => String(expression),
    };

    public static int Int(ExpressionSyntax expression) => Number(expression) switch
    {
        int value => value,
        _ => throw new InvalidArgumentsException($"'{Text.Normalize(expression.ToString())}' is not a whole number"),
    };

    public static double Double(ExpressionSyntax expression) => Number(expression) switch
    {
        int value => value,
        double value => value,
        float value => value,
        decimal value => (double)value,
        long value => value,
        _ => throw new InvalidArgumentsException($"'{Text.Normalize(expression.ToString())}' is not a number"),
    };

    /// <summary>An enum member written as <c>Side.Top</c>, <c>Csd.Side.Top</c> or <c>Alias.Side.Top</c>.</summary>
    public static TEnum Enum<TEnum>(ExpressionSyntax expression)
        where TEnum : struct, System.Enum
    {
        var typeName = typeof(TEnum).Name;
        if (expression is MemberAccessExpressionSyntax access
            && IsName(access.Expression, typeName)
            && System.Enum.TryParse<TEnum>(access.Name.Identifier.ValueText, ignoreCase: false, out var value)
            && System.Enum.IsDefined(value)
            && access.Name is IdentifierNameSyntax)
        {
            return value;
        }

        throw new InvalidArgumentsException($"'{Text.Normalize(expression.ToString())}' is not a {typeName} value");
    }

    /// <summary>Enum flags combined with <c>|</c>.</summary>
    public static TEnum Flags<TEnum>(ExpressionSyntax expression)
        where TEnum : struct, System.Enum
    {
        return expression switch
        {
            ParenthesizedExpressionSyntax parenthesized => Flags<TEnum>(parenthesized.Expression),
            BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.BitwiseOrExpression) =>
                (TEnum)(object)(Convert.ToInt32(Flags<TEnum>(binary.Left), System.Globalization.CultureInfo.InvariantCulture)
                    | Convert.ToInt32(Flags<TEnum>(binary.Right), System.Globalization.CultureInfo.InvariantCulture)),
            _ => Enum<TEnum>(expression),
        };
    }

    /// <summary>A target type written as a string (<c>"IRepository&lt;Order&gt;"</c>) or as <c>nameof(X)</c> (csd-syntax 4.4).</summary>
    public static TypeRef Target(ExpressionSyntax expression)
    {
        var text = NameofArgument(expression)?.ToString() ?? String(expression);
        var type = SyntaxFactory.ParseTypeName(text);
        if (type.ContainsDiagnostics || type.IsMissing || text.Trim().Length == 0)
        {
            throw new InvalidArgumentsException($"\"{text}\" is not a C# type");
        }

        return TypeRefParser.Parse(type);
    }

    private static ExpressionSyntax? NameofArgument(ExpressionSyntax? expression) =>
        expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" }, ArgumentList.Arguments: [var argument] }
            ? argument.Expression
            : null;

    private static bool IsName(ExpressionSyntax expression, string name) => expression switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.ValueText == name,
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText == name,
        AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText == name,
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText == name,
        _ => false,
    };

    private static object? Number(ExpressionSyntax expression) => expression switch
    {
        LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NumericLiteralExpression) => literal.Token.Value,
        PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax operand } when operand.IsKind(SyntaxKind.NumericLiteralExpression) =>
            operand.Token.Value switch
            {
                int value => -value,
                double value => -value,
                float value => -value,
                decimal value => -value,
                long value => -value,
                _ => null,
            },
        PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryPlusExpression, Operand: var operand } => Number(operand),
        _ => null,
    };
}
