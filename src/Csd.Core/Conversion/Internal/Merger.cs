using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Conversion.Internal;

/// <summary>
/// Updates the types of a <c>.csd</c> from code (csd-syntax 6.2, D-71, D-74). The code side is the text
/// <see cref="TypeWriter"/> writes, parsed with <see cref="CsdParser"/>, so both sides have the same element ids.
/// </summary>
internal sealed class Merger
{
    private readonly CsdModel csd;
    private readonly SourceText source;
    private readonly Splice splice = new();
    private readonly HashSet<string> removed = new(StringComparer.Ordinal);

    private Merger(CsdModel csd)
    {
        this.csd = csd;
        source = csd.Tree.GetText();
    }

    /// <summary>The updated text, the types the caller adds (Placement) and notes about types that were kept.</summary>
    public static (string Text, IReadOnlyList<CodeType> NewTypes, IReadOnlyList<Contracts.Diagnostic> Diagnostics) Update(string text, CsdModel csd, CodeModel code)
    {
        var merger = new Merger(csd);
        var top = csd.Types.Where(t => t.ContainingTypeId is null).ToList();
        var ids = top.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        bool InScope(string id) => csd.File.Include.Count > 0 ? TypeFilter.InScope(id, csd.File.Include, csd.File.Exclude) : ids.Contains(id);
        var byId = code.Types.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var added = code.Types.Where(t => InScope(t.Id) && !ids.Contains(t.Id)).ToList();

        // Without Include nothing says which code the diagram follows, so types not found are kept (D-71).
        var gone = csd.File.Include.Count > 0 ? top.Where(t => InScope(t.Id) && !byId.ContainsKey(t.Id)).ToList() : [];
        var goneParts = gone.SelectMany(t => t.Parts).ToHashSet();
        var diagnostics = new List<Contracts.Diagnostic>();
        foreach (var type in top.Where(t => InScope(t.Id)))
        {
            if (byId.TryGetValue(type.Id, out var codeType))
            {
                var mini = CodeSide(codeType);
                merger.UpdateType(type, mini.FindType(type.Id)!, mini);
            }
            else if (goneParts.Contains(type.Parts[0]))
            {
                if (added.Count == 0 && type.Parts.Any(p => CarriesFileAttributes(p) && !FollowedByKeptDeclaration(p, goneParts)))
                {
                    // Its [diagram: ...] lists need a declaration after them; nothing would be left.
                    diagnostics.Add(ConversionDiagnostics.KeptForFileAttributes(type.Id));
                    continue;
                }

                merger.RemoveType(type);
            }
        }

        merger.RemoveEdgesToRemovedTypes();
        return (merger.splice.Apply(text), added, diagnostics);
    }

    private static bool CarriesFileAttributes(MemberDeclarationSyntax part) =>
        part.AttributeLists.Any(l => l.Target?.Identifier.ValueText == "diagram");

    private static bool FollowedByKeptDeclaration(MemberDeclarationSyntax part, HashSet<MemberDeclarationSyntax> gone)
    {
        var siblings = part.Parent switch
        {
            CompilationUnitSyntax unit => unit.Members,
            BaseNamespaceDeclarationSyntax ns => ns.Members,
            _ => default,
        };
        return siblings.SkipWhile(m => m != part).Skip(1).Any(m => !gone.Contains(m));
    }

    /// <summary>The code type as a <c>.csd</c> would have it, parsed on its own.</summary>
    private static CsdModel CodeSide(CodeType type) =>
        CsdParser.Parse((type.Namespace.Length > 0 ? $"namespace {type.Namespace};\n" : "") + TypeWriter.Write(type.Parts));

    private void RemoveType(TypeDecl type)
    {
        foreach (var part in type.Parts)
        {
            splice.Replace(Syntax.RemovalSpan(source, part).Start, Syntax.RemovalSpan(source, part).End, "");
        }

        MarkRemoved(type.Id);
    }

    private void MarkRemoved(string id)
    {
        removed.Add(id);
        foreach (var nested in csd.Types.Where(t => t.ContainingTypeId == id))
        {
            MarkRemoved(nested.Id);
        }
    }

    private void UpdateType(TypeDecl type, TypeDecl code, CsdModel mini)
    {
        var codeText = mini.Tree.GetText();
        var codePart = code.Parts[0];
        var first = type.Parts[0];
        var docToken = Syntax.DocToken(first);
        Syntax.ReplaceDoc(splice, source, docToken, TypeWriter.DocLines(codePart), Syntax.Indent(source, docToken.SpanStart));
        switch (first)
        {
            case DelegateDeclarationSyntax:
                ReplaceRegion(first, codePart, codeText);
                return;
            case TypeDeclarationSyntax { ParameterList: not null } or TypeDeclarationSyntax { OpenBraceToken.IsMissing: true }:
                // A positional record written by hand: the whole declaration comes from the code.
                ReplaceRegion(first, codePart, codeText);
                return;
            case EnumDeclarationSyntax e:
                ReplaceHeader(e, (BaseTypeDeclarationSyntax)codePart, codeText);
                ReplaceEnumBody(e, (EnumDeclarationSyntax)codePart, codeText);
                return;
        }

        ReplaceHeader((BaseTypeDeclarationSyntax)first, (BaseTypeDeclarationSyntax)codePart, codeText);
        var codeMembers = Declarations(code, mini);
        var used = new HashSet<MemberDeclarationSyntax>();
        foreach (var part in type.Parts.Cast<TypeDeclarationSyntax>())
        {
            foreach (var member in part.Members)
            {
                var match = Match(type, member, codeMembers);
                if (match is null)
                {
                    if (member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax && NestedId(type, member) is { } nestedId)
                    {
                        MarkRemoved(nestedId);
                    }

                    var span = Syntax.RemovalSpan(source, member);
                    splice.Replace(span.Start, span.End, "");
                    continue;
                }

                used.Add(match.Value.Syntax);
                if (match.Value.Nested is { } nestedCode)
                {
                    UpdateType(csd.FindType(NestedId(type, member)!)!, nestedCode, mini);
                }
                else
                {
                    var memberDoc = Syntax.DocToken(member);
                    Syntax.ReplaceDoc(splice, source, memberDoc, TypeWriter.DocLines(match.Value.Syntax), Syntax.Indent(source, memberDoc.SpanStart));
                    ReplaceRegion(member, match.Value.Syntax, codeText);
                }
            }
        }

        var kept = ((TypeDeclarationSyntax)first).Members.Count(m => Match(type, m, codeMembers) is not null);
        AddNewMembers((TypeDeclarationSyntax)first, codeMembers.Where(m => !used.Contains(m.Syntax)).Select(m => m.Syntax).ToList(), codeText, kept);
    }

    /// <summary>The code type's member declarations with their ids; nested types with their <see cref="TypeDecl"/>.</summary>
    private static List<(MemberDeclarationSyntax Syntax, HashSet<string> Ids, TypeDecl? Nested)> Declarations(TypeDecl code, CsdModel mini) =>
        [.. ((TypeDeclarationSyntax)code.Parts[0]).Members.Select(m =>
        {
            var nested = mini.Types.FirstOrDefault(t => t.ContainingTypeId == code.Id && t.Parts.Contains(m));
            return (m, nested is null ? IdsOf(code, m) : [nested.Id], nested);
        })];

    private (MemberDeclarationSyntax Syntax, HashSet<string> Ids, TypeDecl? Nested)? Match(TypeDecl type, MemberDeclarationSyntax member, List<(MemberDeclarationSyntax Syntax, HashSet<string> Ids, TypeDecl? Nested)> code)
    {
        var ids = NestedId(type, member) is { } nestedId ? [nestedId] : IdsOf(type, member);
        foreach (var candidate in code)
        {
            if (candidate.Ids.Overlaps(ids) && (candidate.Nested is null) == (member is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)))
            {
                return candidate;
            }
        }

        return null;
    }

    private string? NestedId(TypeDecl type, MemberDeclarationSyntax member) =>
        csd.Types.FirstOrDefault(t => t.ContainingTypeId == type.Id && t.Parts.Contains(member))?.Id;

    private static HashSet<string> IdsOf(TypeDecl type, MemberDeclarationSyntax declaration) =>
        [.. type.Members.Where(m => m.Syntax is not null && !m.IsSynthesized && declaration.Span.Contains(m.Syntax.Span)).Select(m => m.Id)];

    /// <summary>Replaces the declaration after its attribute lists with the code's text; the attribute lists stay.</summary>
    private void ReplaceRegion(MemberDeclarationSyntax member, MemberDeclarationSyntax code, SourceText codeText)
    {
        var start = Syntax.AfterAttributes(member).SpanStart;
        var text = Region(code, codeText, Syntax.Indent(source, start));
        if (source.ToString(TextSpan.FromBounds(start, member.Span.End)).ReplaceLineEndings("\n") != text)
        {
            splice.Replace(start, member.Span.End, text);
        }
    }

    private static string Region(MemberDeclarationSyntax code, SourceText codeText, string indent)
    {
        var start = Syntax.AfterAttributes(code).SpanStart;
        return Syntax.Reindent(codeText.ToString(TextSpan.FromBounds(start, code.Span.End)), Syntax.Indent(codeText, start), indent);
    }

    /// <summary>Modifiers, keyword, name, type parameters, base types and constraints from the code; <c>partial</c> kept.</summary>
    private void ReplaceHeader(BaseTypeDeclarationSyntax part, BaseTypeDeclarationSyntax code, SourceText codeText)
    {
        var start = Syntax.AfterAttributes(part).SpanStart;
        var end = part.OpenBraceToken.GetPreviousToken().Span.End;
        var codeStart = Syntax.AfterAttributes(code).SpanStart;
        var header = codeText.ToString(TextSpan.FromBounds(codeStart, code.OpenBraceToken.GetPreviousToken().Span.End));
        if (part.Modifiers.Any(SyntaxKind.PartialKeyword) && code is TypeDeclarationSyntax t)
        {
            var at = t.Keyword.SpanStart - codeStart;
            header = header[..at] + "partial " + header[at..];
        }

        header = Syntax.Reindent(header, Syntax.Indent(codeText, codeStart), Syntax.Indent(source, start));
        if (source.ToString(TextSpan.FromBounds(start, end)).ReplaceLineEndings("\n") != header)
        {
            splice.Replace(start, end, header);
        }
    }

    /// <summary>Enum literals from the code; a literal kept by name keeps its attribute lists.</summary>
    private void ReplaceEnumBody(EnumDeclarationSyntax e, EnumDeclarationSyntax code, SourceText codeText)
    {
        var typeIndent = Syntax.Indent(source, e.SpanStart);
        var indent = MemberIndent(e, e.Members.Count > 0 ? e.Members[0] : null, typeIndent);
        var lines = new List<string>();
        for (var i = 0; i < code.Members.Count; i++)
        {
            var literal = code.Members[i];
            var old = e.Members.FirstOrDefault(m => m.Identifier.ValueText == literal.Identifier.ValueText);
            lines.AddRange(TypeWriter.DocLines(literal).Select(l => indent + l));
            lines.AddRange(old?.AttributeLists.Select(a => indent + a.ToString()) ?? []);
            lines.Add(indent + codeText.ToString(literal.Span) + (i < code.Members.Count - 1 ? "," : ""));
        }

        var body = string.Concat(lines.Select(l => l + "\n"));
        var start = source.Lines.GetLineFromPosition(e.OpenBraceToken.SpanStart).EndIncludingLineBreak;
        var end = Syntax.LineStart(source, e.CloseBraceToken.SpanStart);
        if (start > end || !Syntax.StartsLine(source, e.CloseBraceToken.SpanStart))
        {
            // { A, B } on one line: the literals get lines of their own.
            splice.Replace(e.OpenBraceToken.Span.End, e.CloseBraceToken.SpanStart, "\n" + body + typeIndent);
            return;
        }

        if (source.ToString(TextSpan.FromBounds(start, end)).ReplaceLineEndings("\n") != body)
        {
            splice.Replace(start, end, body);
        }
    }

    /// <summary>The indentation of the members: that of the first member on a line of its own, else the type's plus four spaces.</summary>
    private string MemberIndent(BaseTypeDeclarationSyntax type, SyntaxNode? firstMember, string typeIndent) =>
        firstMember is not null && Syntax.StartsLine(source, firstMember.SpanStart) && source.Lines.GetLineFromPosition(firstMember.SpanStart).LineNumber != source.Lines.GetLineFromPosition(type.OpenBraceToken.SpanStart).LineNumber
            ? Syntax.Indent(source, firstMember.SpanStart)
            : typeIndent + "    ";

    /// <summary>New members (and nested types) at the end of the first part, before its closing brace.</summary>
    private void AddNewMembers(TypeDeclarationSyntax part, List<MemberDeclarationSyntax> members, SourceText codeText, int kept)
    {
        if (members.Count == 0)
        {
            return;
        }

        var typeIndent = Syntax.Indent(source, part.SpanStart);
        var indent = MemberIndent(part, part.Members.Count > 0 ? part.Members[0] : null, typeIndent);
        var text = (kept > 0 ? "\n" : "") + string.Concat(members.Select(m =>
            string.Concat(TypeWriter.DocLines(m).Select(l => $"{indent}{l}\n")) + indent + Region(m, codeText, indent) + "\n"));
        var brace = part.CloseBraceToken.SpanStart;
        if (Syntax.StartsLine(source, brace))
        {
            splice.Insert(Syntax.LineStart(source, brace), text);
        }
        else
        {
            // A body on one line ({ } or { int X; }): the new members go on lines of their own, the brace too.
            var at = brace;
            while (at > 0 && source[at - 1] is ' ' or '\t')
            {
                at--;
            }

            splice.Replace(at, brace, "\n" + text + typeIndent);
        }
    }

    /// <summary>Type-level <c>Draw</c>, <c>From</c> and <c>To</c> whose target is a removed type (csd-syntax 6.2).</summary>
    private void RemoveEdgesToRemovedTypes()
    {
        if (removed.Count == 0)
        {
            return;
        }

        var gone = csd.Types
            .Where(t => !removed.Contains(t.Id))
            .SelectMany(t => t.Attributes.Select(a => (Owner: t, Attribute: a)))
            .Where(x => x.Attribute switch
            {
                DiagramAttribute.Draw d => d.Target,
                DiagramAttribute.From f => f.Target,
                DiagramAttribute.To t => t.Target,
                _ => null,
            } is { } target && Resolve(target, x.Owner.Namespace) is { } id && removed.Contains(id))
            .Select(x => x.Attribute.Syntax)
            .ToHashSet();
        foreach (var list in gone.Select(a => (AttributeListSyntax)a.Parent!).Distinct())
        {
            RemoveAttributes(list, gone);
        }
    }

    /// <summary>
    /// The diagram type an edge target names: the written name qualified by the owner's namespace or one of its enclosing
    /// namespaces (innermost first), else as written, else the only type with that simple name. Usings are not followed.
    /// </summary>
    private string? Resolve(TypeRef target, string ownerNamespace)
    {
        var candidates = csd.Types.Where(t => Arity(t.Id) == target.Arguments.Count).Select(t => t.Id).ToList();
        for (var ns = ownerNamespace; ; ns = ns.Contains('.', StringComparison.Ordinal) ? ns[..ns.LastIndexOf('.')] : "")
        {
            var qualified = ns.Length == 0 ? target.Name : $"{ns}.{target.Name}";
            if (candidates.FirstOrDefault(id => TypeFilter.Plain(id) == qualified) is { } match)
            {
                return match;
            }

            if (ns.Length == 0)
            {
                break;
            }
        }

        var bySuffix = candidates.Where(id => TypeFilter.Plain(id).EndsWith("." + target.Name, StringComparison.Ordinal)).ToList();
        return bySuffix.Count == 1 ? bySuffix[0] : null;
    }

    private static int Arity(string id)
    {
        var tick = id.LastIndexOf('`');
        return tick > id.LastIndexOf('.') ? int.Parse(id[(tick + 1)..], System.Globalization.CultureInfo.InvariantCulture) : 0;
    }

    /// <summary>Removes the attributes of <paramref name="list"/> that are in <paramref name="gone"/>; the whole list (and its line, if it stands alone) when none is left.</summary>
    private void RemoveAttributes(AttributeListSyntax list, HashSet<AttributeSyntax> gone)
    {
        var kept = list.Attributes.Where(a => !gone.Contains(a)).ToList();
        if (kept.Count > 0)
        {
            splice.Replace(list.Attributes[0].SpanStart, list.Attributes[^1].Span.End, string.Join(", ", kept.Select(a => a.ToString())));
            return;
        }

        var line = source.Lines.GetLineFromPosition(list.SpanStart);
        var alone = source.ToString(TextSpan.FromBounds(line.Start, list.SpanStart)).Trim().Length == 0
            && source.ToString(TextSpan.FromBounds(list.Span.End, line.End)).Trim().Length == 0;
        if (alone)
        {
            splice.Replace(line.Start, line.EndIncludingLineBreak, "");
        }
        else
        {
            splice.Replace(list.SpanStart, list.Span.End, "");
        }
    }
}
