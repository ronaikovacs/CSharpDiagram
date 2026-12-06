using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model.Internal;

/// <summary>Reads the <c>&lt;summary&gt;</c> of a doc comment as plain text (csd-syntax 3.2).</summary>
internal static class DocComments
{
    public static string? Summary(SyntaxNode declaration)
    {
        var comment = declaration.GetLeadingTrivia()
            .Select(t => t.GetStructure())
            .OfType<DocumentationCommentTriviaSyntax>()
            .LastOrDefault();
        var summary = comment?.Content.OfType<XmlElementSyntax>()
            .FirstOrDefault(e => e.StartTag.Name.LocalName.ValueText == "summary");
        if (summary is null)
        {
            return null;
        }

        var sb = new StringBuilder();
        AppendContent(sb, summary.Content);
        var text = Text.Normalize(sb.ToString().Replace('\n', ' '));
        return text.Length == 0 ? null : CollapseSpaces(sb.ToString());
    }

    private static string CollapseSpaces(string text) =>
        string.Join(' ', text.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));

    private static void AppendContent(StringBuilder sb, SyntaxList<XmlNodeSyntax> content)
    {
        foreach (var node in content)
        {
            switch (node)
            {
                case XmlTextSyntax text:
                    foreach (var token in text.TextTokens)
                    {
                        sb.Append(token.IsKind(SyntaxKind.XmlTextLiteralNewLineToken) ? " " : token.ValueText);
                    }

                    break;
                case XmlElementSyntax element:
                    AppendContent(sb, element.Content);
                    break;
                case XmlEmptyElementSyntax empty:
                    sb.Append(EmptyElementText(empty));
                    break;
                default:
                    break;
            }
        }
    }

    private static string EmptyElementText(XmlEmptyElementSyntax element)
    {
        foreach (var attribute in element.Attributes)
        {
            switch (attribute)
            {
                case XmlCrefAttributeSyntax cref:
                    return ShortName(cref.Cref.ToString());
                case XmlNameAttributeSyntax name:
                    return name.Identifier.Identifier.ValueText;
                case XmlTextAttributeSyntax text when text.Name.LocalName.ValueText == "langword":
                    return string.Concat(text.TextTokens.Select(t => t.ValueText));
                default:
                    break;
            }
        }

        return "";
    }

    private static string ShortName(string cref)
    {
        var end = cref.IndexOfAny(['(', '<', '{']);
        var name = end < 0 ? cref : cref[..end];
        return name[(name.LastIndexOf('.') + 1)..];
    }
}
