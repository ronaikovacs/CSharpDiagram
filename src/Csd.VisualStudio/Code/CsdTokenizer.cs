namespace Csd.VisualStudio.Code;

/// <summary>What a piece of .csd text is, for colouring (P-1: own classifier, ADR 0008 amendment).</summary>
public enum CsdTokenKind
{
    Keyword,
    String,
    Comment,
    Number,
    Attribute,
    Type,
    Method,
    EnumMember,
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
        // For type names: ( ) depth, < > depth after a generic name, inside a base list, and the last word seen.
        var parenDepth = 0;
        var angleDepth = 0;
        var baseList = false;
        var declaring = false;
        // Methods, constructors and enum members: { } depth, the depth of an enum's body, and the names of declared types.
        var braceDepth = 0;
        var enumBody = -1;
        var enumPending = false;
        var declared = new HashSet<string>(StringComparer.Ordinal);
        string? lastWord = null;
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
                var previous = PreviousSignificant(text, start, tokens);
                if (attributeDepth == 0 && previous is '[' or ',' or ':' or '.')
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Attribute));
                }
                else if (word == "where")
                {
                    baseList = false;
                    tokens.Add(new(start, i - start, CsdTokenKind.Keyword));
                }
                else if (Keywords.Contains(word))
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Keyword));
                }
                else if (enumBody == braceDepth && attributeDepth < 0 && parenDepth == 0 && previous is '{' or ',' or ']')
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.EnumMember));
                }
                else if (Peek(text, i) == '<' && lastWord is not "new" && angleDepth == 0 && IsGenericCall(text, i))
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Method));
                }
                else if (previous != '.' && IsTypeName(text, i, lastWord, angleDepth > 0 || (baseList && parenDepth == 0) || (Peek(text, i) == '<' && IsIdentifierStart(Peek(text, i + 1)))))
                {
                    tokens.Add(new(start, i - start, CsdTokenKind.Type));
                    if (lastWord is "class" or "interface" or "struct" or "record" or "enum")
                    {
                        declared.Add(word);
                    }
                }
                else if (NextSignificant(text, i) == '(')
                {
                    // A constructor is coloured like its class, as Visual Studio does.
                    tokens.Add(new(start, i - start, declared.Contains(word) && previous != '.' ? CsdTokenKind.Type : CsdTokenKind.Method));
                }

                // Generics only as Name<X (no space, no '<<' or '<='), so 'a < b' and 'a << 2' stay operators.
                if (Peek(text, i) == '<' && IsIdentifierStart(Peek(text, i + 1)) && (previous != '.' || angleDepth > 0))
                {
                    angleDepth++;
                    i++;
                }

                declaring |= word is "class" or "interface" or "struct" or "record" or "enum";
                enumPending |= word == "enum";
                lastWord = word;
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

                parenDepth = c == '(' ? parenDepth + 1 : c == ')' ? Math.Max(0, parenDepth - 1) : parenDepth;
                angleDepth = c == '>' && angleDepth > 0 ? angleDepth - 1 : c is ';' or '{' or '(' or ')' or '=' ? 0 : angleDepth;
                // A base list only follows a type declaration, so a ternary ?: never starts one.
                baseList = c == ':' && declaring && parenDepth == 0 && attributeDepth < 0 ? true : c is '{' or ';' ? false : baseList;
                if (c == '{')
                {
                    braceDepth++;
                    if (enumPending)
                    {
                        enumBody = braceDepth;
                        enumPending = false;
                    }
                }
                else if (c == '}')
                {
                    enumBody = enumBody == braceDepth ? -1 : enumBody;
                    braceDepth = Math.Max(0, braceDepth - 1);
                }
                else if (c == ';')
                {
                    enumPending = false;
                }

                if (c is '{' or '}' or ';')
                {
                    lastWord = null;
                    declaring = false;
                }

                i++;
            }
        }

        return tokens;
    }

    private static readonly HashSet<string> TypeIntroducers = new(StringComparer.Ordinal)
    {
        "class", "interface", "struct", "enum", "record", "new", "typeof", "nameof", "is", "as", "delegate", "event",
    };

    /// <summary>
    /// A heuristic, for colouring only: after <c>class</c>, <c>new</c> and the like, inside generics or a base list,
    /// or a name followed by another name (<c>Color Fill</c>, also <c>Shape? s</c>, <c>Shape[] s</c>).
    /// </summary>
    private static bool IsTypeName(string text, int end, string? lastWord, bool inTypeContext)
    {
        if (inTypeContext || (lastWord is not null && TypeIntroducers.Contains(lastWord)))
        {
            return true;
        }

        var j = end;
        while (j < text.Length && (text[j] == '?' || (text[j] == '[' && Peek(text, j + 1) == ']') || text[j] == ']'))
        {
            j++;
        }

        var spaced = j < text.Length && text[j] is ' ' or '\t';
        while (j < text.Length && text[j] is ' ' or '\t')
        {
            j++;
        }

        return spaced && j < text.Length && (IsIdentifierStart(text[j]) || (text[j] == '@' && IsIdentifierStart(Peek(text, j + 1)))) && !StartsWithKeyword(text, j);
    }

    private static bool StartsWithKeyword(string text, int i)
    {
        var j = i;
        while (j < text.Length && IsIdentifierPart(text[j]))
        {
            j++;
        }

        // "Color where", "Shape in" and the like: the next word is a keyword, so this one is not a declaration type.
        return Keywords.Contains(text.Substring(i, j - i));
    }

    /// <summary>The next character that is not white space or inside a comment.</summary>
    private static char NextSignificant(string text, int i) => Peek(text, SkipSpaceAndComments(text, i));

    private static int SkipSpaceAndComments(string text, int i)
    {
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            else if (text[i] == '/' && Peek(text, i + 1) == '/')
            {
                var end = text.IndexOf('\n', i);
                i = end < 0 ? text.Length : end + 1;
            }
            else if (text[i] == '/' && Peek(text, i + 1) == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 2;
            }
            else
            {
                break;
            }
        }

        return i;
    }

    /// <summary>
    /// <c>Gen&lt;T, List&lt;U&gt;&gt;(</c>: whether the type argument list starting at <paramref name="open"/> ('&lt;') is followed by '(',
    /// so the name before it is a generic method. Only simple type-argument text is accepted.
    /// </summary>
    private static bool IsGenericCall(string text, int open)
    {
        var depth = 0;
        for (var j = open; j < text.Length; j++)
        {
            var c = text[j];
            if (c == '<')
            {
                depth++;
            }
            else if (c == '>')
            {
                if (--depth == 0)
                {
                    return NextSignificant(text, j + 1) == '(';
                }
            }
            else if (!(IsIdentifierPart(c) || c is ',' or '.' or '?' or '[' or ']' or ' ' or '\t'))
            {
                return false;
            }
        }

        return false;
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

    /// <summary>The previous character that is not white space or inside a comment (comments are already in <paramref name="tokens"/>).</summary>
    private static char PreviousSignificant(string text, int i, List<CsdToken> tokens)
    {
        var t = tokens.Count - 1;
        for (i--; i >= 0; i--)
        {
            while (t >= 0 && tokens[t].Start > i)
            {
                t--;
            }

            if (t >= 0 && tokens[t].Kind == CsdTokenKind.Comment && i < tokens[t].Start + tokens[t].Length)
            {
                i = tokens[t].Start;
                continue;
            }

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
