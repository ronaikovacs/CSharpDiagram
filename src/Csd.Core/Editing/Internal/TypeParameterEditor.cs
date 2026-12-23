using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// <c>setTypeParameters</c> (diagram-contract 5.2, T-0165): the type parameters of a type on every part, their constraints, their uses
/// in the type, and the type arguments of every reference to the type in the file. Names are resolved as for <c>renameType</c>.
/// </summary>
internal sealed class TypeParameterEditor
{
    /// <summary>The type argument a reference gets for an added type parameter.</summary>
    private const string Filler = "object";

    private readonly CsdModel _model;
    private readonly TypeDecl _type;
    private readonly IReadOnlyList<TypeParameterChange> _wanted;
    private readonly TypeRenamer.References _finder;
    private readonly SyntaxNode _root;
    private readonly SourceText _source;
    private readonly List<TextChange> _changes = [];

    /// <summary>Per wanted type parameter the index of the existing one, or -1.</summary>
    private readonly int[] _from;

    private TypeParameterEditor(CsdModel model, TypeDecl type, IReadOnlyList<TypeParameterChange> wanted)
    {
        (_model, _type) = (model, type);
        _wanted = [.. wanted.Select(w => w with { Constraints = Normalized(w.Constraints) })];
        _finder = new TypeRenamer.References(model);
        _root = model.Tree.GetRoot();
        _source = model.Tree.GetText();
        _from = [.. wanted.Select(w => w.From is null ? -1 : type.TypeParameters.ToList().IndexOf(w.From))];
    }

    private IEnumerable<string> Added => _wanted.Where((_, i) => _from[i] < 0).Select(w => w.Name);

    private IEnumerable<string> Removed => _type.TypeParameters.Where((_, i) => !_from.Contains(i));

    private bool SameParameters => !Added.Any() && !Removed.Any();

    public static string Apply(SetTypeParametersEdit edit, EditContext c)
    {
        var type = c.Model.FindType(edit.Box) ?? throw EditFailure.Invalid($"Unknown box '{edit.Box}'.");
        return new TypeParameterEditor(c.Model, type, edit.Parameters).Run(c.Newline);
    }

    /// <summary>The id of a type after it got <paramref name="count"/> type parameters.</summary>
    public static string WithArity(string id, int count)
    {
        var last = id.LastIndexOf('.') + 1;
        var tick = id.IndexOf('`', last);
        return (tick < 0 ? id : id[..tick]) + (count == 0 ? "" : $"`{count}");
    }

    private string Run(string newline)
    {
        Check();
        IReadOnlyList<TextSpan> references = SameParameters ? [] : References();
        Declarations(newline);
        Uses();
        CheckRemoved();

        // A change inside a deleted or replaced stretch goes with it.
        var changes = _changes.Distinct().Where(c => !_changes.Any(o => o.Span != c.Span && o.Span.Length > 0 && o.Span.Contains(c.Span) && (c.Span.Length > 0 || (c.Span.Start > o.Span.Start && c.Span.Start < o.Span.End))))
            .OrderBy(c => c.Span.Start).ThenBy(c => c.Span.Length).ToList();
        var result = _source.WithChanges(changes).ToString();
        CheckResult(references.Count(r => !changes.Any(c => c.Span.Contains(r))), result);
        return result;
    }

    // --- Checks --------------------------------------------------------------------------------

    private void Check()
    {
        if (_type.Kind == Contracts.TypeKind.Enum)
        {
            throw EditFailure.Invalid("An enum cannot have type parameters.");
        }

        for (var i = 0; i < _wanted.Count; i++)
        {
            var (name, from, constraints) = (_wanted[i].Name, _wanted[i].From, _wanted[i].Constraints);
            if (from is not null && _from[i] < 0)
            {
                throw EditFailure.Invalid($"'{_type.Name}' has no type parameter '{from}'.");
            }

            if (i > 0 && _from[i] >= 0 && _from[i] <= _from[i - 1] || (i > 0 && _from[i] >= 0 && _from[i - 1] < 0))
            {
                throw EditFailure.Invalid("Existing type parameters keep their order; new ones go last.");
            }

            if (!TypeHandlers.IsTypeName(name))
            {
                throw EditFailure.Invalid($"'{name}' is not a valid type parameter name.");
            }

            if (_wanted.Take(i).Any(w => w.Name == name))
            {
                throw EditFailure.Invalid($"Two type parameters are called '{name}'.");
            }

            if (constraints is not null)
            {
                CheckConstraints(name, constraints);
            }

            if (from != name)
            {
                CheckName(name, from);
            }
        }

        var newId = WithArity(_type.Id, _wanted.Count);
        if (newId != _type.Id && _model.FindType(newId) is not null)
        {
            throw EditFailure.Invalid($"There is already a type '{_type.Name}' with {(_wanted.Count == 0 ? "no type parameters" : _wanted.Count == 1 ? "one type parameter" : $"{_wanted.Count} type parameters")}.");
        }
    }

    /// <summary>A new name must not clash with the type or its members (CS0694, CS0102) or change what a name inside the type means.</summary>
    private void CheckName(string name, string? from)
    {
        if (name == _type.Name || _type.Members.Any(m => m.Name == name && m.Kind != MemberKind.Constructor) || _model.Types.Any(t => t.ContainingTypeId == _type.Id && t.Name == name))
        {
            throw EditFailure.Invalid($"'{name}' is the name of '{_type.Name}' or of one of its members or nested types.");
        }

        foreach (var node in Names())
        {
            if (node.Identifier.ValueText == name && !_type.TypeParameters.Contains(name) && _finder.IsTypeName(node, name, _type))
            {
                throw EditFailure.Invalid($"'{name}' already means something else in '{_type.Name}'.");
            }

            if (from is not null && _finder.IsTypeParameterOf(node, from, _type) && TypeRenamer.References.DeclaresInside(node, name, _type))
            {
                throw EditFailure.Invalid($"A method or nested type of '{_type.Name}' that uses '{from}' already has a type parameter '{name}'.");
            }
        }
    }

    private void CheckConstraints(string name, string constraints)
    {
        var tree = CSharpSyntaxTree.ParseText($"class X<{name}> where {name} : {constraints} {{ }}");
        var root = (CompilationUnitSyntax)tree.GetRoot();
        if (tree.GetDiagnostics().Any() || root.Members is not [ClassDeclarationSyntax { ConstraintClauses: [var clause], Members.Count: 0 }]
            || root.DescendantTrivia().Any(t => !t.IsKind(SyntaxKind.WhitespaceTrivia)))
        {
            throw EditFailure.Invalid($"'{constraints}' are not valid constraints for '{name}'.");
        }

        var parts = clause.Constraints.Select(c => c.ToString()).ToList();
        bool Primary(int i) => clause.Constraints[i] is ClassOrStructConstraintSyntax or DefaultConstraintSyntax || parts[i] is "notnull" or "unmanaged";
        if (Enumerable.Range(1, parts.Count - 1).FirstOrDefault(Primary) is var late and > 0)
        {
            throw EditFailure.Invalid($"'{parts[late]}' must be the first constraint of '{name}'.");
        }

        for (var i = 0; i < parts.Count; i++)
        {
            var problem = clause.Constraints[i] is ConstructorConstraintSyntax && i < parts.Count - 1 ? $"'new()' must be the last constraint of '{name}'."
                : clause.Constraints[i] is ConstructorConstraintSyntax && parts[0] is "struct" or "unmanaged" && i > 0 ? $"'{parts[0]}' and 'new()' cannot be combined for '{name}'."
                : clause.Constraints[i] is DefaultConstraintSyntax ? $"'default' is not possible as a constraint of '{name}'."
                : parts.IndexOf(parts[i]) < i ? $"'{parts[i]}' is there twice for '{name}'."
                : null;
            if (problem is not null)
            {
                throw EditFailure.Invalid(problem);
            }
        }

        if (clause.DescendantNodes().OfType<IdentifierNameSyntax>().FirstOrDefault(n => Removed.Contains(n.Identifier.ValueText) && _wanted.All(w => w.Name != n.Identifier.ValueText)) is { } gone)
        {
            throw EditFailure.Invalid($"'{gone}' is still used in the constraints of '{name}'.");
        }
    }

    /// <summary>A removed type parameter must not be used any more once the changes so far are made.</summary>
    private void CheckRemoved()
    {
        foreach (var name in Removed)
        {
            var use = Names().FirstOrDefault(n => _finder.IsTypeParameterOf(n, name, _type)
                && !_changes.Any(c => c.Span.Contains(n.Span))
                && n.Parent is not XmlNameAttributeSyntax);
            if (use is not null)
            {
                throw EditFailure.Invalid($"'{name}' is still used in {Where(use)}.");
            }
        }
    }

    private string Where(SyntaxNode use)
    {
        if (_type.Members.FirstOrDefault(m => Written(m) is { } syntax && syntax.Span.Contains(use.Span)) is { } member)
        {
            return $"'{(member.Kind == MemberKind.Constructor ? $"the constructor of {_type.Name}" : member.Name)}'";
        }

        return use.Ancestors().Any(a => a is BaseListSyntax && _type.Parts.Contains(a.Parent!)) ? "the base list"
            : use.FirstAncestorOrSelf<TypeParameterConstraintClauseSyntax>() is { } clause && _type.Parts.Contains(clause.Parent!) ? $"the constraints of '{clause.Name}'"
            : $"'{_type.Name}' (line {_source.Lines.GetLineFromPosition(use.SpanStart).LineNumber + 1})";
    }

    /// <summary>The member's whole declaration (a field's syntax is only its name and value), or the parameter of a record.</summary>
    private SyntaxNode? Written(MemberDecl member) =>
        member.Syntax?.FirstAncestorOrSelf<MemberDeclarationSyntax>() is { } declaration && !_type.Parts.Contains(declaration) ? declaration : member.Syntax;

    /// <summary>Every changed reference must resolve to the type, and references to other types must still resolve to them.</summary>
    private void CheckResult(int references, string result)
    {
        if (SameParameters)
        {
            return;
        }

        var newId = WithArity(_type.Id, _wanted.Count);
        var after = CsdParser.Parse(result);
        var finder = new TypeRenamer.References(after);
        static List<string> Ids(SyntaxNode root, TypeRenamer.References finder, string name) =>
            [.. root.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>().Where(n => n.Identifier.ValueText == name).Select(finder.Resolve).OfType<string>()];
        var now = Ids(after.Tree.GetRoot(), finder, _type.Name);
        var others = Ids(_root, _finder, _type.Name).Count(id => id != _type.Id);
        if (after.FindType(newId) is null || now.Count(id => id == newId) < references || now.Count(id => id != newId) < others)
        {
            throw EditFailure.Invalid($"This would change what references to '{_type.Name}' mean.");
        }
    }

    // --- Changes -------------------------------------------------------------------------------

    private static TypeParameterListSyntax? Parameters(MemberDeclarationSyntax part) => part switch
    {
        TypeDeclarationSyntax t => t.TypeParameterList,
        DelegateDeclarationSyntax d => d.TypeParameterList,
        _ => null,
    };

    private static SyntaxList<TypeParameterConstraintClauseSyntax> Clauses(MemberDeclarationSyntax part) => part switch
    {
        TypeDeclarationSyntax t => t.ConstraintClauses,
        DelegateDeclarationSyntax d => d.ConstraintClauses,
        _ => default,
    };

    /// <summary>All simple names in the type's parts, doc comments included.</summary>
    private IEnumerable<SimpleNameSyntax> Names() => _type.Parts.SelectMany(p => p.DescendantNodes(descendIntoTrivia: true)).OfType<SimpleNameSyntax>();

    private void Declarations(string newline)
    {
        foreach (var part in _type.Parts)
        {
            var list = Parameters(part);
            Arguments(TypeRenamer.Identifier(part).Span.End, list?.Span, [.. list?.Parameters.Select(p => p.Span) ?? []], [.. Added], "<", ">");
            RemoveDocs(part);
        }

        for (var i = 0; i < _wanted.Count; i++)
        {
            var wanted = _wanted[i];
            var current = _from[i] < 0 ? null : _type.ConstraintTexts.GetValueOrDefault(wanted.From!);
            if (wanted.Constraints == current)
            {
                continue;
            }

            var constraints = wanted.Constraints is { } text ? InNewNames(wanted.Name, text) : null;
            var clauses = _type.Parts.SelectMany(p => Clauses(p)).Where(c => c.Name.Identifier.ValueText == wanted.From).ToList();
            if (constraints is null)
            {
                clauses.ForEach(RemoveClause);
            }
            else if (clauses.Count > 0 && _from[i] >= 0)
            {
                clauses.ForEach(c => _changes.Add(new TextChange(TextSpan.FromBounds(c.Constraints[0].SpanStart, c.Constraints[^1].Span.End), constraints)));
            }
            else
            {
                AddClause(_type.Parts[0], $"where {wanted.Name} : {constraints}", newline);
            }
        }

        foreach (var clause in _type.Parts.SelectMany(p => Clauses(p)).Where(c => Removed.Contains(c.Name.Identifier.ValueText)))
        {
            RemoveClause(clause);
        }
    }

    /// <summary>
    /// Changed constraints replace the old ones whole. The current name of a renamed type parameter still stands for it there
    /// (the popup shows the constraints with it), unless it is now the name of another one.
    /// </summary>
    private string InNewNames(string name, string constraints)
    {
        var clause = Clause(name, constraints);
        foreach (var node in clause.DescendantNodes().OfType<SimpleNameSyntax>().Where(n => n.Identifier.ValueText == _type.Name))
        {
            var outer = node.Parent is QualifiedNameSyntax q && q.Right == node ? $"{q.Left}.{_type.Name}" : _type.Name;
            var arity = (node as GenericNameSyntax)?.TypeArgumentList.Arguments.Count ?? 0;
            var id = WithArity(_type.Id, arity);
            if (arity != _wanted.Count && $".{WithArity(_type.Id, 0)}".EndsWith($".{outer}", StringComparison.Ordinal) && id == _type.Id)
            {
                throw EditFailure.Invalid($"'{node}' in the constraints of '{name}' does not fit the new type parameters of '{_type.Name}'.");
            }
        }

        var start = clause.Constraints[0].SpanStart;
        var changes = clause.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Where(n => n != clause.Name && n.Parent is not (QualifiedNameSyntax or AliasQualifiedNameSyntax) && _wanted.All(w => w.Name != n.Identifier.ValueText))
            .Select(n => (n.Span, _wanted.FirstOrDefault(w => w.From == n.Identifier.ValueText)?.Name))
            .Where(c => c.Name is not null)
            .Select(c => new TextChange(new TextSpan(c.Span.Start - start, c.Span.Length), c.Name!));
        return SourceText.From(constraints).WithChanges(changes).ToString();
    }

    private static TypeParameterConstraintClauseSyntax Clause(string name, string constraints) =>
        ((ClassDeclarationSyntax)((CompilationUnitSyntax)CSharpSyntaxTree.ParseText($"class X<{name}> where {name} : {constraints} {{ }}").GetRoot()).Members[0]).ConstraintClauses[0];

    private void AddClause(MemberDeclarationSyntax part, string clause, string newline)
    {
        var clauses = Clauses(part);
        var end = clauses.Count > 0 ? clauses[^1].Span.End : part switch
        {
            TypeDeclarationSyntax t => t.BaseList?.Span.End ?? t.ParameterList?.Span.End ?? t.TypeParameterList?.Span.End ?? t.Identifier.Span.End,
            DelegateDeclarationSyntax d => d.ParameterList.Span.End,
            _ => throw EditFailure.Invalid("The type cannot have constraints."),
        };
        var before = " ";
        if (clauses.Count > 0)
        {
            var line = _source.Lines.GetLineFromPosition(clauses[^1].SpanStart);
            var indent = _source.ToString(TextSpan.FromBounds(line.Start, clauses[^1].SpanStart));
            before = string.IsNullOrWhiteSpace(indent) ? newline + indent : before;
        }

        _changes.Add(new TextChange(new TextSpan(end, 0), before + clause));
    }

    /// <summary>Deletes the clause with the space before it, unless a comment stands there.</summary>
    private void RemoveClause(TypeParameterConstraintClauseSyntax clause)
    {
        var start = clause.WhereKeyword.GetPreviousToken().Span.End;
        var plain = string.IsNullOrWhiteSpace(_source.ToString(TextSpan.FromBounds(start, clause.SpanStart)));
        _changes.Add(new TextChange(TextSpan.FromBounds(plain ? start : clause.SpanStart, clause.Span.End), ""));
    }

    /// <summary>Deletes the <c>typeparam</c> doc comments of removed type parameters; a <c>typeparamref</c> becomes plain code text.</summary>
    private void RemoveDocs(MemberDeclarationSyntax part)
    {
        foreach (var name in part.DescendantNodes(descendIntoTrivia: true).OfType<IdentifierNameSyntax>().Where(n => n.Parent is XmlNameAttributeSyntax && Removed.Any(r => _finder.IsTypeParameterOf(n, r, _type))))
        {
            var tag = name.Parent!.Parent;
            var (element, written) = tag switch
            {
                XmlElementStartTagSyntax start => ((SyntaxNode?)start.Parent, start.Name.ToString()),
                XmlEmptyElementSyntax empty => (empty, empty.Name.ToString()),
                _ => (null, ""),
            };
            if (element is not null && written == "typeparamref")
            {
                _changes.Add(new TextChange(element.Span, $"<c>{name.Identifier.ValueText}</c>"));
                continue;
            }

            if (element is null || written != "typeparam")
            {
                continue;
            }

            var (first, last) = (_source.Lines.GetLineFromPosition(element.SpanStart), _source.Lines.GetLineFromPosition(element.Span.End));
            var alone = _source.ToString(TextSpan.FromBounds(first.Start, element.SpanStart)).Trim() == "///" && string.IsNullOrWhiteSpace(_source.ToString(TextSpan.FromBounds(element.Span.End, last.End)));
            _changes.Add(new TextChange(alone ? TextSpan.FromBounds(first.Start, last.EndIncludingLineBreak) : element.Span, ""));
        }
    }

    /// <summary>The new names where the type parameters are used, declared, constrained or described.</summary>
    private void Uses()
    {
        var renamed = _wanted.Where(w => w.From is not null && w.From != w.Name).ToDictionary(w => w.From!, w => w.Name, StringComparer.Ordinal);
        if (renamed.Count == 0)
        {
            return;
        }

        foreach (var parameter in _type.Parts.SelectMany(p => Parameters(p)?.Parameters ?? default).Where(p => renamed.ContainsKey(p.Identifier.ValueText)))
        {
            _changes.Add(new TextChange(parameter.Identifier.Span, renamed[parameter.Identifier.ValueText]));
        }

        foreach (var node in Names())
        {
            if (renamed.TryGetValue(node.Identifier.ValueText, out var name) && _finder.IsTypeParameterOf(node, node.Identifier.ValueText, _type))
            {
                _changes.Add(new TextChange(node.Identifier.Span, name));
            }
        }
    }

    /// <summary>
    /// The type arguments of every reference to the type: <c>object</c> for an added type parameter (decided by the user, 2026-12-23).
    /// Inside the type, where it stands for itself (<c>Node&lt;T&gt; Next</c> in <c>Node&lt;T&gt;</c>), the new type parameter is passed on.
    /// </summary>
    /// <returns>Where the names of the references are.</returns>
    private List<TextSpan> References()
    {
        var names = new List<TextSpan>();
        foreach (var node in _root.DescendantNodes(descendIntoTrivia: true).OfType<SimpleNameSyntax>())
        {
            if (_finder.Resolve(node) != _type.Id)
            {
                continue;
            }

            names.Add(node.Identifier.Span);
            var list = (node as GenericNameSyntax)?.TypeArgumentList;
            var cref = node.Ancestors().Any(a => a is CrefSyntax);
            if (list is not null && list.Arguments.Any(a => a is OmittedTypeArgumentSyntax))
            {
                _changes.Add(new TextChange(list.Span, _wanted.Count == 0 ? "" : $"<{new string(',', _wanted.Count - 1)}>"));
                continue;
            }

            var itself = !node.Ancestors().Any(a => a is AttributeSyntax) && node.Ancestors().Any(a => _type.Parts.Contains(a))
                && (list is null || list.Arguments.Select(a => a.ToString()).SequenceEqual(_type.TypeParameters))
                && !Added.Any(a => TypeRenamer.References.DeclaresInside(node, a, _type));
            var (open, close) = cref ? ("{", "}") : ("<", ">");
            Arguments(node.Identifier.Span.End, list?.Span, [.. list?.Arguments.Select(a => a.Span) ?? []], [.. Added.Select(a => itself || (cref && NamesOnly(node, list)) ? a : Filler)], open, close);
        }

        foreach (var (span, id) in _finder.StringNames(_type.Name).Where(n => n.Id == _type.Id).ToList())
        {
            var (list, arguments) = InString(span.End);
            Arguments(span.End, list, arguments, [.. Added.Select(_ => Filler)], "<", ">");
        }

        return names;
    }

    /// <summary>
    /// True for a reference in a cref whose arguments are names: outside a parameter list, or in one with the names the cref itself gives
    /// (<c>Box{X}.Merge(Box{X})</c>).
    /// </summary>
    private static bool NamesOnly(SyntaxNode node, TypeArgumentListSyntax? list) =>
        !node.Ancestors().Any(p => p is CrefParameterSyntax)
        || (list is not null && node.Ancestors().OfType<CrefSyntax>().Last().DescendantNodes(n => n is not BaseCrefParameterListSyntax)
            .OfType<TypeArgumentListSyntax>().Any(l => l.ToString() == list.ToString()));

    /// <summary>The changes that drop the removed entries of a type parameter or argument list and add <paramref name="added"/> at its end.</summary>
    private void Arguments(int nameEnd, TextSpan? list, IReadOnlyList<TextSpan> entries, IReadOnlyList<string> added, string open, string close)
    {
        if (SameParameters)
        {
            return;
        }

        var kept = _from.Where(i => i >= 0).ToList();
        var more = string.Join(", ", added);
        if (list is not { } span)
        {
            _changes.Add(new TextChange(new TextSpan(nameEnd, 0), open + more + close));
        }
        else if (kept.Count == 0)
        {
            _changes.Add(new TextChange(span, _wanted.Count == 0 ? "" : open + more + close));
        }
        else
        {
            Delete(entries[0].Start, entries[kept[0]].Start);
            foreach (var (a, b) in kept.Zip(kept.Skip(1)))
            {
                Delete(entries[a].End, entries[b - 1].End);
            }

            Delete(entries[kept[^1]].End, entries[^1].End);
            if (added.Count > 0)
            {
                _changes.Add(new TextChange(new TextSpan(entries[^1].End, 0), ", " + more));
            }
        }

        void Delete(int start, int end)
        {
            if (end > start)
            {
                _changes.Add(new TextChange(TextSpan.FromBounds(start, end), ""));
            }
        }
    }

    /// <summary>The type argument list written at <paramref name="start"/> in a string literal: <c>&lt;A, B&lt;C&gt;&gt;</c>.</summary>
    private (TextSpan? List, IReadOnlyList<TextSpan> Arguments) InString(int start)
    {
        while (_source[start] == ' ')
        {
            start++;
        }

        if (_source[start] != '<')
        {
            return (null, []);
        }

        var arguments = new List<TextSpan>();
        var (depth, begin) = (0, start + 1);
        for (var i = start; i < _source.Length && _source[i] != '"'; i++)
        {
            depth += _source[i] switch { '<' => 1, '>' => -1, _ => 0 };
            if (depth == 0 || (depth == 1 && _source[i] == ','))
            {
                while (_source[begin] == ' ')
                {
                    begin++;
                }

                arguments.Add(TextSpan.FromBounds(begin, i));
                begin = i + 1;
            }

            if (depth == 0)
            {
                return (TextSpan.FromBounds(start, i + 1), arguments);
            }
        }

        return (null, []);
    }

    private static string? Normalized(string? constraints) =>
        string.IsNullOrWhiteSpace(constraints) ? null : string.Join(' ', constraints.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
