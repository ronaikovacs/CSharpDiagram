using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace T0002;

/// <summary>Approach (a): change the syntax tree with SyntaxFactory, then diff old and new trees.</summary>
static class TreeEdits
{
    static IReadOnlyList<TextChange> Diff(SyntaxNode oldRoot, SyntaxNode newRoot) =>
        newRoot.SyntaxTree.GetChanges(oldRoot.SyntaxTree).ToList();

    static SyntaxNode Reparse(SyntaxNode newRoot) =>
        CSharpSyntaxTree.ParseText(newRoot.ToFullString(), new CSharpParseOptions(LanguageVersion.Latest)).GetRoot();

    public static IReadOnlyList<TextChange> ReplaceArgs(SyntaxNode root, MemberDeclarationSyntax decl, string name, string args)
    {
        var attr = decl.AttributeLists.SelectMany(l => l.Attributes).First(a => a.Name.ToString() == name);
        var newAttr = attr.WithArgumentList(SyntaxFactory.ParseAttributeArgumentList($"({args})"));
        return Diff(root, root.ReplaceNode(attr, newAttr));
    }

    public static IReadOnlyList<TextChange> AddList(SyntaxNode root, MemberDeclarationSyntax decl, string attrText)
    {
        var list = SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(
            SyntaxFactory.Attribute(SyntaxFactory.ParseName(attrText.Split('(')[0]),
                attrText.Contains('(') ? SyntaxFactory.ParseAttributeArgumentList(attrText[attrText.IndexOf('(')..]) : null)));
        // Naive: AddAttributeLists, then let Roslyn place trivia.
        var newDecl = decl.AddAttributeLists(list);
        return Diff(root, root.ReplaceNode(decl, newDecl));
    }

    public static IReadOnlyList<TextChange> AddListFormatted(SyntaxNode root, MemberDeclarationSyntax decl, string attrText)
    {
        // Careful: move the declaration's leading trivia (doc comment + indentation) onto the new list,
        // and give the old first token only the indentation.
        var first = decl.GetFirstToken();
        var leading = first.LeadingTrivia;
        var indent = leading.LastOrDefault(t => t.IsKind(SyntaxKind.WhitespaceTrivia));
        var nl = SpanEdits.Newline(root);
        var list = SyntaxFactory.ParseCompilationUnit($"[{attrText}]class X{{}}").Members[0].AttributeLists[0]
            .WithLeadingTrivia(leading)
            .WithTrailingTrivia(SyntaxFactory.EndOfLine(nl));
        var bare = decl.ReplaceToken(first, first.WithLeadingTrivia(indent == default ? default : SyntaxFactory.TriviaList(indent)));
        var newDecl = bare.WithAttributeLists(bare.AttributeLists.Insert(0, list));
        return Diff(root, root.ReplaceNode(decl, newDecl));
    }

    public static IReadOnlyList<TextChange> RemoveList(SyntaxNode root, AttributeListSyntax list, SyntaxRemoveOptions options) =>
        Diff(root, root.RemoveNode(list, options)!);
}
