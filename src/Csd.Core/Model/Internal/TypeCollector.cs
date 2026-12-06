using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model.Internal;

/// <summary>One declaration part of a type, with its place in the file and its default visibility (internal at top level, public in an interface, private in other types).</summary>
internal sealed record TypePart(string Id, string Namespace, string? ContainingTypeId, Visibility DefaultVisibility, MemberDeclarationSyntax Syntax);

/// <summary>Walks the tree and collects every type declaration part and using directive (Visitor, ADR 0009).</summary>
internal sealed class TypeCollector(CancellationToken cancellationToken) : CSharpSyntaxWalker
{
    private readonly Stack<string> _namespaces = new();
    private readonly Stack<(string Id, bool IsInterface)> _containingTypes = new();

    public List<TypePart> Parts { get; } = [];

    public List<UsingDirective> Usings { get; } = [];

    private string CurrentNamespace => _namespaces.Count == 0 ? "" : _namespaces.Peek();

    public override void VisitUsingDirective(UsingDirectiveSyntax node)
    {
        Usings.Add(new UsingDirective(
            Text.Normalize(node.NamespaceOrType.ToString()),
            node.Alias?.Name.Identifier.ValueText,
            node.StaticKeyword.IsKind(SyntaxKind.StaticKeyword),
            node.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword),
            CurrentNamespace));
    }

    public override void VisitNamespaceDeclaration(NamespaceDeclarationSyntax node) => VisitNamespace(node);

    public override void VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node) => VisitNamespace(node);

    private void VisitNamespace(BaseNamespaceDeclarationSyntax node)
    {
        var name = Text.Normalize(node.Name.ToString());
        _namespaces.Push(_namespaces.Count == 0 ? name : $"{CurrentNamespace}.{name}");
        foreach (var child in node.ChildNodes())
        {
            Visit(child);
        }

        _namespaces.Pop();
    }

    public override void VisitClassDeclaration(ClassDeclarationSyntax node) => VisitType(node);

    public override void VisitStructDeclaration(StructDeclarationSyntax node) => VisitType(node);

    public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) => VisitType(node);

    public override void VisitRecordDeclaration(RecordDeclarationSyntax node) => VisitType(node);

    public override void VisitEnumDeclaration(EnumDeclarationSyntax node) => VisitType(node);

    public override void VisitDelegateDeclaration(DelegateDeclarationSyntax node) => VisitType(node);

    private void VisitType(MemberDeclarationSyntax node)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var name = Declarations.NameOf(node);
        var arity = Declarations.TypeParametersOf(node)?.Parameters.Count ?? 0;
        var simple = arity == 0 ? name : $"{name}`{arity}";
        var (containing, inInterface) = _containingTypes.Count == 0 ? (null, false) : _containingTypes.Peek();
        var id = containing is not null
            ? $"{containing}.{simple}"
            : CurrentNamespace.Length == 0 ? simple : $"{CurrentNamespace}.{simple}";

        var visibility = containing is null ? Visibility.Internal : inInterface ? Visibility.Public : Visibility.Private;
        Parts.Add(new TypePart(id, CurrentNamespace, containing, visibility, node));

        if (node is TypeDeclarationSyntax type)
        {
            _containingTypes.Push((id, node is InterfaceDeclarationSyntax));
            foreach (var member in type.Members)
            {
                Visit(member);
            }

            _containingTypes.Pop();
        }
    }
}
