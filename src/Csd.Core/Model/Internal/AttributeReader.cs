using Csd.Core.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using A = Csd.Core.Model.DiagramAttribute;
using Diagnostic = Csd.Core.Contracts.Diagnostic;
using DiagnosticSeverity = Csd.Core.Contracts.DiagnosticSeverity;

namespace Csd.Core.Model.Internal;

/// <summary>Recognises diagram attributes (csd-syntax 4.1) and reads them into typed records (4.2).</summary>
internal sealed class AttributeReader(IReadOnlyList<UsingDirective> usings, IReadOnlySet<string> declaredTypeNames, SourceText source, List<Diagnostic> diagnostics)
{
    public const string MisplacedFileList = "CSD0001";
    public const string UnknownAttribute = "CSD0004";
    public const string NotAllowedHere = "CSD0005";
    public const string InvalidArguments = "CSD0006";
    public const string SetTwice = "CSD0003";
    public const string InvalidColor = "CSD0007";
    public const string AnchorClamped = "CSD0008";
    public const string InvalidPath = "CSD0009";
    public const string SeveralEdgeKinds = "CSD0010";
    public const string SourcesOnParameter = "CSD0011";
    public const string NameClash = "CSD0012";
    public const string UnsupportedVersion = "CSD0013";
    public const string RemovedInFormat = "CSD0014";

    /// <summary>The format the file is read as (set once the file-level lists are read; D-108).</summary>
    public string Format { get; set; } = FormatVersion.Current;

    public const string FileTarget = "diagram";

    /// <summary>Reads the diagram attributes of the lists without a target (<c>[X]</c>, not <c>[property: X]</c>).</summary>
    public List<A> Read(IEnumerable<AttributeListSyntax> lists, AttributePlacement placement, string @namespace) =>
        ReadTarget(lists, null, placement, @namespace);

    /// <summary>Reads the diagram attributes of the lists with the given target (null: no target).</summary>
    public List<A> ReadTarget(IEnumerable<AttributeListSyntax> lists, string? target, AttributePlacement placement, string @namespace)
    {
        var result = new List<A>();
        foreach (var list in lists.Where(l => l.Target?.Identifier.ValueText == target))
        {
            foreach (var attribute in list.Attributes)
            {
                if (ReadOne(attribute, placement, @namespace) is { } read)
                {
                    result.Add(read with { Source = Text.ToRange(source, attribute.Span) });
                }
            }
        }

        return result;
    }

    /// <summary>A <c>[diagram: …]</c> list that is not at file level: warning, ignored (csd-syntax 2).</summary>
    public void WarnMisplaced(AttributeListSyntax list) =>
        Warn(list.Span, MisplacedFileList, "A [diagram: …] list must come after the using directives and before the first namespace or type; ignored.");

    private A? ReadOne(AttributeSyntax attribute, AttributePlacement placement, string @namespace)
    {
        if (Recognise(attribute.Name, @namespace) is not var (name, typeArguments, qualified))
        {
            return null;
        }

        var info = DiagramAttributeCatalog.Find(name);
        if (info is null)
        {
            if (qualified)
            {
                Warn(attribute.Span, UnknownAttribute, $"'{Text.Normalize(attribute.Name.ToString())}' is not a diagram attribute.");
            }

            return null;
        }

        try
        {
            var arguments = new AttributeArguments(attribute);
            var hasTarget = info.TargetPlacement != AttributePlacement.None
                && (typeArguments is not null || AttributeArguments.IsStringOrNameof(arguments.First) || arguments.HasNamed("target"));
            if (typeArguments is not null && (info.TargetPlacement == AttributePlacement.None || typeArguments.Arguments.Count != 1))
            {
                throw new InvalidArgumentsException("takes no type arguments, or exactly one target type");
            }

            var allowed = hasTarget ? info.TargetPlacement : info.Placement;
            if ((allowed & placement) == 0)
            {
                var form = hasTarget ? $"{info.Name} with a target type" : $"'{info.Name}'";
                return Invalid(attribute, info.Name, NotAllowedHere, $"{form} is not allowed on {Describe(placement)}; ignored.");
            }

            var target = typeArguments is not null ? TypeRefParser.Parse(typeArguments.Arguments[0]) : null;
            if (!qualified && declaredTypeNames.Contains(info.Name))
            {
                Report(attribute.Span, DiagnosticSeverity.Info, NameClash, $"'{info.Name}' is also a type declared in this file; write [Csd.{info.Name}] to keep the file clear.");
            }

            return Check(Parse(attribute, info.Name, arguments, hasTarget, target), placement);
        }
        catch (InvalidArgumentsException e)
        {
            return Invalid(attribute, info.Name, InvalidArguments, $"Invalid arguments for '{info.Name}': {e.Message}; ignored.");
        }
    }

    private A Parse(AttributeSyntax syntax, string name, AttributeArguments args, bool hasTarget, TypeRef? target)
    {
        // Target form: generic (target already known) or string/nameof first argument.
        var offset = 0;
        if (hasTarget && target is null)
        {
            var byName = args.HasNamed("target");
            target = AttributeArguments.Target(args.Required(0, "target"));
            offset = byName ? 0 : 1;
        }

        switch (name)
        {
            case "Version":
                return End(args, 1, new A.Version(syntax, AttributeArguments.String(args.Required(0, "version"))));
            case "Title":
                return End(args, 1, new A.Title(syntax, AttributeArguments.String(args.Required(0, "title"))));
            case "Include":
                return End(args, int.MaxValue, new A.Include(syntax, Patterns(args)));
            case "Exclude":
                return End(args, int.MaxValue, new A.Exclude(syntax, Patterns(args)));
            case "Canvas":
                return End(args, 2, new A.Canvas(syntax, Positive(args.Required(0, "width")), Positive(args.Required(1, "height"))));
            case "MemberStyle":
                return End(args, 1, new A.MemberStyle(syntax, AttributeArguments.Enum<MemberStyleKind>(args.Required(0, "style"))));
            case "ShowTypeVisibility":
                return End(args, 0, new A.ShowTypeVisibility(syntax));
            case "ShowTemplateBoxes":
                return End(args, 0, new A.ShowTemplateBoxes(syntax));
            case "Position":
                return End(args, 2, new A.Position(syntax, AttributeArguments.Int(args.Required(0, "x")), AttributeArguments.Int(args.Required(1, "y"))));
            case "Size":
                return End(args, 2, new A.Size(syntax, Positive(args.Required(0, "width")), Positive(args.Required(1, "height"))));
            case "Collapsed":
                return End(args, 0, new A.Collapsed(syntax));
            case "Color":
                return End(args, 1, new A.Color(syntax, AttributeArguments.String(args.Required(0, "color"))));
            case "Note":
                return End(args, 3, new A.Note(syntax, AttributeArguments.String(args.Required(0, "text")), AttributeArguments.Int(args.Required(1, "x")), AttributeArguments.Int(args.Required(2, "y"))));
            case "Hide":
                return End(args, 0, new A.Hide(syntax));
            case "Show":
                return End(args, 0, new A.Show(syntax));
            case "ShowDependencies":
            case "HideDependencies":
                var sources = args.Get(0, "sources");
                var value = sources is null ? DependencySource.All : AttributeArguments.Flags<DependencySource>(sources);
                return End(args, 1, name == "ShowDependencies"
                    ? new A.ShowDependencies(syntax, value, sources is not null)
                    : new A.HideDependencies(syntax, value, sources is not null));
            case "Association":
            case "Aggregation":
            case "Composition":
                var kind = System.Enum.Parse<AssociationKind>(name);
                var multiplicity = AttributeArguments.NullableString(args.Get(0, "multiplicity"));
                var ownerMultiplicity = AttributeArguments.NullableString(args.Get(1, "ownerMultiplicity"));
                if (Format != "0.1" && (multiplicity is not null || ownerMultiplicity is not null))
                {
                    // D-108: in 0.2 the member's type is the only source of the multiplicity.
                    Warn(syntax.Span, RemovedInFormat, $"'{name}' takes no multiplicity in format {Format}; the member's type gives it. Ignored.");
                    return End(args, 2, new A.EdgeKind(syntax, kind, null, null));
                }

                return End(args, 2, new A.EdgeKind(syntax, kind, multiplicity, ownerMultiplicity));
            case "NoEdge":
                return End(args, 0, new A.NoEdge(syntax));
            case "Qualifier":
                return End(args, int.MaxValue, new A.Qualifier(syntax, QualifierNames(args)));
            case "Label" when Format == "0.1":
                return End(args, 3, new A.Label(syntax, AttributeArguments.String(args.Required(0, "text")), AttributeArguments.Int(args.Required(1, "x")), AttributeArguments.Int(args.Required(2, "y"))));
            case "Label":
                // D-108: in 0.2 the role name is the member name; Label keeps only the offset.
                // The 0.1 form: a text argument by name, or three positional arguments.
                if (args.HasNamed("text") || args.Get(2, "\0") is not null)
                {
                    _ = args.Get(0, "text");
                    Warn(syntax.Span, RemovedInFormat, $"'Label' takes no text in format {Format}; the member name is shown. The text is ignored.");
                    return End(args, 3, new A.Label(syntax, null, AttributeArguments.Int(args.Required(1, "x")), AttributeArguments.Int(args.Required(2, "y"))));
                }

                return End(args, 2, new A.Label(syntax, null, AttributeArguments.Int(args.Required(0, "x")), AttributeArguments.Int(args.Required(1, "y"))));
            case "Draw":
                return End(args, int.MaxValue, new A.Draw(syntax, target, [.. args.Rest(offset, "path").Select(AttributeArguments.Int)]));
            case "From":
            case "To":
                var side = AttributeArguments.Enum<Side>(args.Required(offset, "side"));
                var at = args.Get(offset + 1, "position") is { } position ? AttributeArguments.Double(position) : 0.5;
                return End(args, offset + 2, name == "From" ? new A.From(syntax, target, side, at) : new A.To(syntax, target, side, at));
            default:
                throw new InvalidOperationException($"No reader for diagram attribute '{name}'.");
        }
    }

    /// <summary>Value rules of single attributes: CSD0007, CSD0008, CSD0009, CSD0011, CSD0013.</summary>
    private A Check(A attribute, AttributePlacement placement)
    {
        switch (attribute)
        {
            case A.Color color when !Colors.IsValid(color.Value):
                return Invalid(color.Syntax, "Color", InvalidColor, $"'{color.Value}' is not a valid colour (#rrggbb, #rrggbbaa or a CSS colour name); ignored.");
            case A.Draw draw when draw.Path.Count == 0 || draw.Path[0] <= 0:
                return Invalid(draw.Syntax, "Draw", InvalidPath, "Draw needs at least one number, and the first must be positive; ignored.");
            case A.From start when start.At is < 0 or > 1:
                return start with { At = Clamp(start.Syntax, start.At) };
            case A.To end when end.At is < 0 or > 1:
                return end with { At = Clamp(end.Syntax, end.At) };
            case A.ShowDependencies { SourcesGiven: true } show when placement == AttributePlacement.Parameter:
                WarnSourcesOnParameter(show.Syntax);
                return show with { Sources = DependencySource.All, SourcesGiven = false };
            case A.HideDependencies { SourcesGiven: true } hide when placement == AttributePlacement.Parameter:
                WarnSourcesOnParameter(hide.Syntax);
                return hide with { Sources = DependencySource.All, SourcesGiven = false };
            case A.Version version when !FormatVersion.Supported.Contains(version.Value):
                Warn(version.Syntax.Span, UnsupportedVersion, $"Format version \"{version.Value}\" is not supported by this build; read as version {FormatVersion.Current}.");
                return attribute;
            default:
                return attribute;
        }
    }

    private double Clamp(AttributeSyntax syntax, double value)
    {
        var clamped = Math.Clamp(value, 0, 1);
        Warn(syntax.Span, AnchorClamped, $"Anchor position {value.ToString(System.Globalization.CultureInfo.InvariantCulture)} is outside 0–1; clamped to {clamped.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
        return clamped;
    }

    private void WarnSourcesOnParameter(AttributeSyntax syntax) =>
        Warn(syntax.Span, SourcesOnParameter, "Dependency sources are not allowed on a parameter; the sources are ignored.");

    /// <summary>
    /// Rules across the attributes of one element (all partial parts together): CSD0010 for several edge kinds,
    /// CSD0003 for a single-valued attribute set twice. Target forms are checked per target by Diagram (D-06).
    /// </summary>
    public void CheckElement(IReadOnlyList<A> attributes)
    {
        var edgeKinds = attributes.Where(a => a is A.EdgeKind or A.NoEdge).ToList();
        foreach (var later in edgeKinds.Skip(1))
        {
            Warn(later.Syntax.Span, SeveralEdgeKinds, "A member may carry only one of Association, Aggregation, Composition and NoEdge; the last one wins.");
        }

        var singleValued = attributes
            .Where(a => a is not (A.EdgeKind or A.NoEdge or A.Invalid) && a is not A.Draw { Target: not null } and not A.From { Target: not null } and not A.To { Target: not null })
            .Select(a => (Attribute: a, Info: DiagramAttributeCatalog.Find(a.GetType().Name)!))
            .Where(x => !x.Info.Repeatable || x.Info.TargetPlacement != AttributePlacement.None);
        foreach (var group in singleValued.GroupBy(x => x.Info.Name))
        {
            foreach (var later in group.Skip(1))
            {
                Warn(later.Attribute.Syntax.Span, SetTwice, $"'{group.Key}' is set more than once on this element; the last one wins.");
            }
        }
    }

    private static A End(AttributeArguments args, int count, A attribute)
    {
        args.End(count);
        return attribute;
    }

    private static List<string> Patterns(AttributeArguments args)
    {
        var patterns = args.Rest(0, "patterns").Select(AttributeArguments.String).ToList();
        return patterns.Count > 0 ? patterns : throw new InvalidArgumentsException("needs at least one pattern");
    }

    private static List<string> QualifierNames(AttributeArguments args)
    {
        var names = args.Rest(0, "names").Select(AttributeArguments.String).ToList();
        if (names.Count == 0)
        {
            throw new InvalidArgumentsException("needs at least one name");
        }

        if (names.FirstOrDefault(n => !SyntaxFacts.IsValidIdentifier(n)) is { } invalid)
        {
            throw new InvalidArgumentsException($"'{invalid}' is not a valid name");
        }

        return names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } twice
            ? throw new InvalidArgumentsException($"the name '{twice.Key}' is given twice")
            : names;
    }

    private static int Positive(ExpressionSyntax expression)
    {
        var value = AttributeArguments.Int(expression);
        return value > 0 ? value : throw new InvalidArgumentsException($"'{value}' must be positive");
    }

    /// <summary>The attribute name, its type arguments and whether it was qualified; null if it is not in the <c>Csd</c> namespace (4.1).</summary>
    private (string Name, TypeArgumentListSyntax? TypeArguments, bool Qualified)? Recognise(NameSyntax name, string @namespace)
    {
        switch (name)
        {
            case IdentifierNameSyntax identifier when ImportsCsd(@namespace):
                return (identifier.Identifier.ValueText, null, false);
            case GenericNameSyntax generic when ImportsCsd(@namespace):
                return (generic.Identifier.ValueText, generic.TypeArgumentList, false);
            case QualifiedNameSyntax qualified when IsCsd(qualified.Left, @namespace):
                return Simple(qualified.Right);
            case QualifiedNameSyntax qualified when Text.Normalize(qualified.Left.ToString()) is var left
                && (left.StartsWith(DiagramAttributeCatalog.Namespace + ".", StringComparison.Ordinal) || left.StartsWith("global::" + DiagramAttributeCatalog.Namespace + ".", StringComparison.Ordinal)):
                // Csd.Foo.Bar: in the Csd namespace but not a diagram attribute (CSD0004).
                return ($"{left}.{qualified.Right.Identifier.ValueText}", null, true);
            case AliasQualifiedNameSyntax alias when InScope(@namespace).Any(u => u.Alias == alias.Alias.Identifier.ValueText && IsCsdName(u.Name)):
                return Simple(alias.Name);
            default:
                return null;
        }
    }

    private static (string, TypeArgumentListSyntax?, bool) Simple(SimpleNameSyntax name) =>
        name is GenericNameSyntax generic ? (generic.Identifier.ValueText, generic.TypeArgumentList, true) : (name.Identifier.ValueText, null, true);

    private bool IsCsd(NameSyntax left, string @namespace)
    {
        var text = Text.Normalize(left.ToString());
        return text is DiagramAttributeCatalog.Namespace or "global::" + DiagramAttributeCatalog.Namespace
            || InScope(@namespace).Any(u => u.Alias == text && IsCsdName(u.Name));
    }

    private bool ImportsCsd(string @namespace) =>
        InScope(@namespace).Any(u => u.Alias is null && !u.IsStatic && IsCsdName(u.Name));

    /// <remarks>Known limit: usings are matched by namespace name, so a using in one <c>namespace A { }</c> block also counts in another block of the same name.</remarks>
    private IEnumerable<UsingDirective> InScope(string @namespace) =>
        usings.Where(u => u.Namespace.Length == 0 || u.Namespace == @namespace || @namespace.StartsWith(u.Namespace + ".", StringComparison.Ordinal));

    private static bool IsCsdName(string name) => name is DiagramAttributeCatalog.Namespace or "global::" + DiagramAttributeCatalog.Namespace;

    private static string Describe(AttributePlacement placement) => placement switch
    {
        AttributePlacement.File => "the file",
        AttributePlacement.Type => "a type",
        AttributePlacement.NestedType => "a nested type",
        AttributePlacement.Member => "a field or property",
        AttributePlacement.Method => "a method, constructor, indexer or operator",
        AttributePlacement.OtherMember => "an event or enum literal",
        AttributePlacement.Parameter => "a parameter",
        _ => placement.ToString(),
    };

    private A.Invalid Invalid(AttributeSyntax attribute, string name, string code, string message)
    {
        Warn(attribute.Span, code, message);
        return new A.Invalid(attribute, name, message);
    }

    private void Warn(TextSpan span, string code, string message) => Report(span, DiagnosticSeverity.Warning, code, message);

    private void Report(TextSpan span, DiagnosticSeverity severity, string code, string message) =>
        diagnostics.Add(new Diagnostic(Text.ToRange(source, span), severity, code, message));
}
