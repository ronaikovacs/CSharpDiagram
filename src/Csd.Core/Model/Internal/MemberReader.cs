using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Diagnostic = Csd.Core.Contracts.Diagnostic;
using DiagnosticSeverity = Csd.Core.Contracts.DiagnosticSeverity;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Model.Internal;

/// <summary>Reads the members of one type (csd-syntax 3.2, 3.5; diagram-contract 3.2).</summary>
internal sealed class MemberReader(string typeId, string typeName, string @namespace, TypeKind kind, SourceText source, AttributeReader attributes, List<Diagnostic> diagnostics)
{
    public const string ImplementationCode = "CSD0002";

    public const string SeveralVariablesCode = "CSD0015";

    public const string NonPublicInterfaceMemberCode = "CSD0016";

    private const string ImplementationMessage = "Implementation is ignored by the diagram; a .csd holds declarations only.";

    private readonly Visibility _defaultVisibility = kind is TypeKind.Interface ? Visibility.Public : Visibility.Private;

    /// <summary>Synthesized members (records, primary constructors, delegates) first, then declared members in file order.</summary>
    public List<MemberDecl> Read(IReadOnlyList<MemberDeclarationSyntax> parts)
    {
        var declared = parts.SelectMany(DeclaredMembers).ToList();
        var isReadOnly = parts.Any(p => p.Modifiers.Any(SyntaxKind.ReadOnlyKeyword));
        var synthesized = parts.SelectMany(p => Synthesized(p, declared, isReadOnly)).ToList();
        return [.. synthesized, .. declared];
    }

    private IEnumerable<MemberDecl> DeclaredMembers(MemberDeclarationSyntax part) => part switch
    {
        TypeDeclarationSyntax type => type.Members.SelectMany(Members),
        EnumDeclarationSyntax @enum => @enum.Members.Select(EnumLiteral),
        _ => [],
    };

    private IEnumerable<MemberDecl> Members(MemberDeclarationSyntax member)
    {
        if (kind is TypeKind.Interface && member is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            && member.Modifiers.FirstOrDefault(m => m.Kind() is SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword) is { RawKind: not 0 } access)
        {
            // D-174: interface members are public; the member is still read as written.
            diagnostics.Add(new Diagnostic(Text.ToRange(source, access.Span), DiagnosticSeverity.Error, NonPublicInterfaceMemberCode, $"Interface members are public; remove '{access.ValueText}'."));
        }

        switch (member)
        {
            case FieldDeclarationSyntax field:
                return Variables(field, field.Declaration, MemberKind.Field, []);
            case EventFieldDeclarationSyntax @event:
                return Variables(@event, @event.Declaration, MemberKind.Event, []);
            case PropertyDeclarationSyntax property:
                WarnIfPresent(property.Initializer, property.ExpressionBody);
                return [Member(property, Name(property.ExplicitInterfaceSpecifier, property.Identifier.ValueText), MemberKind.Property, property.Type, [], Accessors(property.AccessorList, property.ExpressionBody))];
            case EventDeclarationSyntax @event:
                return [Member(@event, Name(@event.ExplicitInterfaceSpecifier, @event.Identifier.ValueText), MemberKind.Event, @event.Type, [], Accessors(@event.AccessorList, null))];
            case IndexerDeclarationSyntax indexer:
                WarnIfPresent(indexer.ExpressionBody);
                return [Member(indexer, Name(indexer.ExplicitInterfaceSpecifier, "this"), MemberKind.Indexer, indexer.Type, indexer.ParameterList.Parameters, Accessors(indexer.AccessorList, indexer.ExpressionBody), brackets: true)];
            case MethodDeclarationSyntax method:
                WarnIfPresent(method.Body, method.ExpressionBody);
                return [Member(method, Name(method.ExplicitInterfaceSpecifier, method.Identifier.ValueText), MemberKind.Method, method.ReturnType, method.ParameterList.Parameters, [], method.TypeParameterList, method.ConstraintClauses)];
            case ConstructorDeclarationSyntax constructor:
                WarnIfPresent(constructor.Body, constructor.ExpressionBody, constructor.Initializer);
                return [Member(constructor, typeName, MemberKind.Constructor, null, constructor.ParameterList.Parameters, [])];
            case OperatorDeclarationSyntax @operator:
                WarnIfPresent(@operator.Body, @operator.ExpressionBody);
                var symbol = Text.Normalize($"operator {@operator.CheckedKeyword.Text} {@operator.OperatorToken.Text}");
                return [Member(@operator, symbol, MemberKind.Operator, @operator.ReturnType, @operator.ParameterList.Parameters, [])];
            case ConversionOperatorDeclarationSyntax conversion:
                WarnIfPresent(conversion.Body, conversion.ExpressionBody);
                var name = Text.Normalize($"{conversion.ImplicitOrExplicitKeyword.Text} operator {conversion.CheckedKeyword.Text} {TypeRefParser.Parse(conversion.Type).Text}");
                return [Member(conversion, name, MemberKind.ConversionOperator, conversion.Type, conversion.ParameterList.Parameters, [])];
            default:
                // Nested types are read as types; destructors and incomplete members are not part of the subset.
                return [];
        }
    }

    private IEnumerable<MemberDecl> Variables(BaseFieldDeclarationSyntax declaration, VariableDeclarationSyntax variables, MemberKind memberKind, IReadOnlyList<string> accessors)
    {
        if (variables.Variables.Count > 1)
        {
            // D-173: one variable per declaration; the variables are still read.
            diagnostics.Add(new Diagnostic(Text.ToRange(source, declaration.Span), DiagnosticSeverity.Error, SeveralVariablesCode, "Declare each variable on its own line: a field declares one variable in a .csd."));
        }

        // Read once: every declarator shares the declaration's attributes.
        var shared = Attributes(declaration.AttributeLists, PlacementOf(memberKind));
        foreach (var variable in variables.Variables)
        {
            if (!declaration.Modifiers.Any(SyntaxKind.ConstKeyword))
            {
                // A const needs its value (without one it is a syntax error), so it is not implementation.
                WarnIfPresent(variable.Initializer);
            }

            yield return Member(declaration, variable.Identifier.ValueText, memberKind, variables.Type, [], accessors, readAttributes: shared) with { Syntax = variable };
        }
    }

    private MemberDecl EnumLiteral(EnumMemberDeclarationSyntax literal) => new(
        $"{typeId}::{literal.Identifier.ValueText}",
        literal.Identifier.ValueText,
        MemberKind.EnumLiteral,
        Visibility.Public,
        false,
        false,
        null,
        [],
        [],
        [],
        [],
        Attributes(literal.AttributeLists, AttributePlacement.OtherMember),
        DocComments.Summary(literal),
        Text.ToRange(source, literal.Span),
        literal,
        false);

    private MemberDecl Member(
        MemberDeclarationSyntax syntax,
        string name,
        MemberKind memberKind,
        TypeSyntax? type,
        SeparatedSyntaxList<ParameterSyntax> parameters,
        IReadOnlyList<string> accessors,
        TypeParameterListSyntax? typeParameters = null,
        SyntaxList<TypeParameterConstraintClauseSyntax> constraints = default,
        bool brackets = false,
        IReadOnlyList<DiagramAttribute>? readAttributes = null)
    {
        var modifiers = syntax.Modifiers;
        var parameterDecls = parameters.Select(Parameter).ToList();
        var hasSignature = memberKind is MemberKind.Method or MemberKind.Constructor or MemberKind.Indexer or MemberKind.Operator or MemberKind.ConversionOperator;
        // A generic method's id carries its arity like a generic type's (D-14): Get`1(int) differs from Get(int).
        var arity = typeParameters is { Parameters.Count: > 0 } list ? $"`{list.Parameters.Count}" : "";
        return new MemberDecl(
            Id(name + arity, hasSignature ? parameterDecls : null, brackets),
            name,
            memberKind,
            Declarations.VisibilityOf(modifiers) ?? _defaultVisibility,
            modifiers.Any(SyntaxKind.StaticKeyword) || modifiers.Any(SyntaxKind.ConstKeyword),
            modifiers.Any(SyntaxKind.AbstractKeyword),
            type is null ? null : TypeRefParser.Parse(type),
            parameterDecls,
            accessors,
            typeParameters?.Parameters.Select(p => p.Identifier.ValueText).ToList() ?? [],
            Declarations.Constraints(constraints),
            readAttributes ?? Attributes(syntax.AttributeLists, PlacementOf(memberKind)),
            DocComments.Summary(syntax),
            Text.ToRange(source, syntax.Span),
            syntax,
            false)
        {
            Modifiers = [.. modifiers.Select(m => m.ValueText)],
        };
    }

    private IEnumerable<MemberDecl> Synthesized(MemberDeclarationSyntax part, List<MemberDecl> declared, bool isReadOnly)
    {
        switch (part)
        {
            case DelegateDeclarationSyntax @delegate:
                yield return SynthesizedMember(@delegate, "Invoke", MemberKind.Method, TypeRefParser.Parse(@delegate.ReturnType), @delegate.ParameterList.Parameters, []);
                break;
            case TypeDeclarationSyntax { ParameterList: { } primary } type:
                if (type is RecordDeclarationSyntax record)
                {
                    var accessors = record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) && !isReadOnly
                        ? (string[])["get", "set"]
                        : ["get", "init"];
                    foreach (var parameter in primary.Parameters)
                    {
                        if (!declared.Any(m => m.Name == parameter.Identifier.ValueText))
                        {
                            yield return SynthesizedProperty(parameter, accessors);
                        }
                    }
                }

                var constructor = SynthesizedMember(type, typeName, MemberKind.Constructor, null, primary.Parameters, []);
                if (!declared.Any(m => m.Id == constructor.Id))
                {
                    yield return constructor with { Source = Text.ToRange(source, primary.Span) };
                }

                break;
            default:
                break;
        }
    }

    private MemberDecl SynthesizedMember(MemberDeclarationSyntax owner, string name, MemberKind memberKind, TypeRef? type, SeparatedSyntaxList<ParameterSyntax> parameters, IReadOnlyList<string> accessors)
    {
        var parameterDecls = parameters.Select(Parameter).ToList();
        return new MemberDecl(
            Id(name, parameterDecls, brackets: false),
            name,
            memberKind,
            Visibility.Public,
            false,
            false,
            type,
            parameterDecls,
            accessors,
            [],
            [],
            [],
            null,
            Text.ToRange(source, owner.Span),
            null,
            true);
    }

    private MemberDecl SynthesizedProperty(ParameterSyntax parameter, IReadOnlyList<string> accessors) => new(
        $"{typeId}::{parameter.Identifier.ValueText}",
        parameter.Identifier.ValueText,
        MemberKind.Property,
        Visibility.Public,
        false,
        false,
        Type(parameter),
        [],
        accessors,
        [],
        [],
        Attributes(parameter.AttributeLists, AttributePlacement.Member, "property"),
        null,
        Text.ToRange(source, parameter.Span),
        null,
        true);

    private List<DiagramAttribute> Attributes(SyntaxList<AttributeListSyntax> lists, AttributePlacement placement, string? target = null)
    {
        var read = attributes.ReadTarget(lists, target, placement, @namespace);
        attributes.CheckElement(read);
        return read;
    }

    private static AttributePlacement PlacementOf(MemberKind memberKind) => memberKind switch
    {
        MemberKind.Field or MemberKind.Property => AttributePlacement.Member,
        MemberKind.Event or MemberKind.EnumLiteral => AttributePlacement.OtherMember,
        _ => AttributePlacement.Method,
    };

    private string Id(string name, IReadOnlyList<ParameterDecl>? parameters, bool brackets)
    {
        if (parameters is null)
        {
            return $"{typeId}::{name}";
        }

        var types = string.Join(',', parameters.Select(p => p.Type.Text));
        return brackets ? $"{typeId}::{name}[{types}]" : $"{typeId}::{name}({types})";
    }

    private static string Name(ExplicitInterfaceSpecifierSyntax? explicitInterface, string name) =>
        explicitInterface is null ? name : $"{Text.Normalize(explicitInterface.Name.ToString())}.{name}";

    private ParameterDecl Parameter(ParameterSyntax parameter)
    {
        var modifiers = parameter.Modifiers.Where(m => !m.IsKind(SyntaxKind.ScopedKeyword)).Select(m => m.Text).ToList();
        return new ParameterDecl(
            parameter.Identifier.ValueText,
            Type(parameter),
            modifiers.Count == 0 ? null : string.Join(' ', modifiers),
            parameter.Default is not null,
            Attributes(parameter.AttributeLists, AttributePlacement.Parameter));
    }

    private static TypeRef Type(ParameterSyntax parameter) =>
        parameter.Type is null ? new TypeRef("", [], false, 0, "") : TypeRefParser.Parse(parameter.Type);

    private List<string> Accessors(AccessorListSyntax? list, ArrowExpressionClauseSyntax? expressionBody)
    {
        if (list is null)
        {
            return expressionBody is null ? [] : ["get"];
        }

        foreach (var accessor in list.Accessors)
        {
            WarnIfPresent(accessor.Body, accessor.ExpressionBody);
        }

        return [.. list.Accessors.Select(a => a.Keyword.ValueText)];
    }

    private void WarnIfPresent(params SyntaxNode?[] implementations)
    {
        foreach (var node in implementations)
        {
            if (node is not null)
            {
                diagnostics.Add(new Diagnostic(Text.ToRange(source, node.Span), DiagnosticSeverity.Warning, ImplementationCode, ImplementationMessage));
            }
        }
    }
}
