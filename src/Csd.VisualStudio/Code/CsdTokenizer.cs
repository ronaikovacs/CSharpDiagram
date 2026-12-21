namespace Csd.VisualStudio.Code;

/// <summary>What a piece of .csd text is, for colouring (P-1: own classifier, ADR 0008 amendment).</summary>
public enum CsdTokenKind
{
    Keyword,
    String,
    Comment,
    Number,
    Attribute,
}

/// <summary>A coloured piece of the text.</summary>
public readonly record struct CsdToken(int Start, int Length, CsdTokenKind Kind);

/// <summary>
/// A small C# lexer for colouring only: comments, strings (regular, verbatim, raw, interpolated as a whole),
/// characters, numbers, keywords and attribute names. It never fails: unknown text is just not coloured.
/// </summary>
public static class CsdTokenizer
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue",
        "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally",
        "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
        "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "virtual", "void", "volatile", "while",
        "add", "async", "await", "dynamic", "file", "get", "global", "init", "nameof", "nint", "notnull", "nuint", "partial",
        "record", "remove", "required", "scoped", "set", "unmanaged", "value", "var", "when", "where", "with", "yield",
    };

    public static List<CsdToken> Tokenize(string text)
    {
        var tokens = new List<CsdToken>();
        var i = 0;
        // -1: not inside [ ]; otherwise the depth of ( ) inside an attribute list.
        var attributeDepth = -1;
        while (i < text.Length)
        {
            var c = text[i];
            var start = i;
            if (c == '/' && Peek(text, i + 1) == '/')
            {
                i = EndOfLine(text, i);
                tokens.Add(new(start, i - start, CsdTokenKind.Comment));
            }
            else if (c == '/' && Peek(text, i + 1) == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 2;
                tokens.Add(new(start, i - start, CsdTokenKind.Comment));
            }
            else if (c == '"' || ((c == '@' || c == '$') && IsStringStart(text, i)))
            {
                i = EndOfString(text, i);
                tokens.Add(new(start, i - start, CsdTokenKind.String));
            }
            else if (c == '\'')
            {
                i++;
                while (i < text.Length && text[i] != '\'' && text[i] != '\n')
                {
                    i += text[i] == '\\' ? 2 : 1;
                }

                i = Math.Min(text.Length, i + 1);
                tokens.Add(new(start, i - start, CsdTokenKind.String));
            }
            else if (char.IsDigit(c) && (i == 0 || !IsIdentifierPart(text[i - 1])))
            {
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_' || (text[i] == '.' && char.IsDigit(Peek(text, i + 1)))))
                {
                    i++;
                }

                tokens.Add(new(start, i - start, CsdTokenKind.Number));
            }
            else if (IsIdentifierStart(c) || (c == '@' && IsIdentifierStart(Peek(text, i + 1))))
            {
                i++;
                while (i < text.Length && IsIdentifierPart(text[i]))
                {
                    i++;
                }

                var word = text.Substring(start, i - start);
                if (attributeDepth == 0 && PreviousSignificant(text, start) is '[' or ',' or ':' or '.')
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Attribute));
                }
                else if (Keywords.Contains(word))
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Keyword));
                }
            }
            else
            {
                if (c == '[' && attributeDepth < 0 && !IsIndexer(text, i))
                {
                    attributeDepth = 0;
                }
                else if (c == '(' && attributeDepth >= 0)
                {
                    attributeDepth++;
                }
                else if (c == ')' && attributeDepth > 0)
                {
                    attributeDepth--;
                }
                else if (c == ']' && attributeDepth == 0)
                {
                    attributeDepth = -1;
                }

                i++;
            }
        }

        return tokens;
    }

    private static char Peek(string text, int i) => i < text.Length ? text[i] : '\0';

    private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';

    private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';

    private static int EndOfLine(string text, int i)
    {
        var end = text.IndexOf('\n', i);
        return end < 0 ? text.Length : (end > 0 && text[end - 1] == '\r' ? end - 1 : end);
    }

    private static bool IsStringStart(string text, int i)
    {
        while (i < text.Length && (text[i] == '@' || text[i] == '$'))
        {
            i++;
        }

        return Peek(text, i) == '"';
    }

    private static int EndOfString(string text, int i)
    {
        var verbatim = false;
        while (text[i] != '"')
        {
            verbatim |= text[i] == '@';
            i++;
        }

        var quotes = 0;
        while (Peek(text, i + quotes) == '"')
        {
            quotes++;
        }

        if (quotes >= 3)
        {
            // Raw string: ends at the same number of quotes.
            var end = text.IndexOf(new string('"', quotes), i + quotes, StringComparison.Ordinal);
            return end < 0 ? text.Length : end + quotes;
        }

        i++;
        while (i < text.Length)
        {
            if (text[i] == '"')
            {
                if (verbatim && Peek(text, i + 1) == '"')
                {
                    i += 2;
                    continue;
                }

                return i + 1;
            }

            if (!verbatim && (text[i] == '\n' || text[i] == '\r'))
            {
                return i;
            }

            i += !verbatim && text[i] == '\\' ? 2 : 1;
        }

        return text.Length;
    }

    private static char PreviousSignificant(string text, int i)
    {
        for (i--; i >= 0; i--)
        {
            if (!char.IsWhiteSpace(text[i]))
            {
                return text[i];
            }
        }

        return '\0';
    }

    /// <summary>`a[0]`, `int[]`: a bracket right after an identifier or another bracket is no attribute.</summary>
    private static bool IsIndexer(string text, int i) => i > 0 && (IsIdentifierPart(text[i - 1]) || text[i - 1] is ']' or ')' or '?' or '>');
}
