using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Tests.Model;

public class DiagramAttributeTests
{
    private const string Using = "using Csd;\n";

    private static CsdModel Parse(string text) => CsdParser.Parse(text);

    /// <summary>The single attribute on type T (written before <c>class T</c>, or inside it).</summary>
    private static A OnType(string attributes, string body = "", string kind = "class") =>
        Assert.Single(Parse($"{Using}{attributes} {kind} T : IBase {{ {body} }}").FindType("T")!.Attributes);

    private static A OnMember(string member) =>
        Assert.Single(Assert.Single(Parse($"{Using}[diagram: Version(\"0.1\")]\nclass T {{ {member} }}").FindType("T")!.Members).Attributes);

    private static FileSettings File(string lists, string rest = "class T {}") => Parse($"{Using}{lists}\n{rest}").File;

    // --- File attributes ---------------------------------------------------------------

    [Fact]
    public void FileAttributes()
    {
        var file = File("""
            [diagram: Version("0.1"), Title("Shop"), Include("Shop.*", "Billing.Invoice"), Exclude("Shop.Internal.*")]
            [diagram: Canvas(1200, 800), MemberStyle(MemberStyleKind.CSharp), ShowTypeVisibility]
            """);

        Assert.Equal("0.1", file.Version);
        Assert.Equal("Shop", file.Title);
        Assert.Equal(["Shop.*", "Billing.Invoice"], file.Include);
        Assert.Equal(["Shop.Internal.*"], file.Exclude);
        Assert.Equal(new CanvasSize(1200, 800), file.Canvas);
        Assert.Equal(MemberStyleKind.CSharp, file.MemberStyle);
        Assert.True(file.ShowTypeVisibility);
        Assert.Equal(7, file.Attributes.Count);
        Assert.Equal(2, file.Lists.Count);
    }

    [Fact]
    public void FileDefaults()
    {
        var file = File("");

        Assert.Equal((null, null, MemberStyleKind.Uml, false, null), (file.Version, file.Title, file.MemberStyle, file.ShowTypeVisibility, file.Canvas));
        Assert.Empty(file.Attributes);
    }

    [Fact]
    public void LastFileValueWinsAndPatternsAccumulate()
    {
        var file = File("""[diagram: Title("A"), Include("X.*")] [diagram: Title("B"), Include("Y.*")]""");

        Assert.Equal("B", file.Title);
        Assert.Equal(["X.*", "Y.*"], file.Include);
    }

    [Fact]
    public void FileNotesAndDependenciesAreInAttributesInOrder()
    {
        var file = File("""[diagram: Note("Free", 10, 20), ShowDependencies(DependencySource.Parameter | DependencySource.EventType), HideDependencies]""");

        var note = Assert.IsType<A.Note>(file.Attributes[0]);
        Assert.Equal(("Free", 10, 20), (note.Text, note.X, note.Y));
        var show = Assert.IsType<A.ShowDependencies>(file.Attributes[1]);
        Assert.Equal((DependencySource.Parameter | DependencySource.EventType, true), (show.Sources, show.SourcesGiven));
        var hide = Assert.IsType<A.HideDependencies>(file.Attributes[2]);
        Assert.Equal((DependencySource.All, false), (hide.Sources, hide.SourcesGiven));
    }

    [Fact]
    public void FileListBeforeANamespaceIsFileLevel()
    {
        var model = Parse($"{Using}[diagram: Title(\"Shop\")]\nnamespace Shop;\nclass T {{}}");

        Assert.Equal("Shop", model.File.Title);
        Assert.Empty(model.Diagnostics);
        Assert.Empty(model.FindType("Shop.T")!.Attributes);
    }

    [Fact]
    public void FileListBeforeTheFirstTypeIsNotATypeAttribute()
    {
        var model = Parse($"{Using}[diagram: Title(\"Shop\")]\n[Position(1, 2)]\nclass T {{}}");

        Assert.Equal("Shop", model.File.Title);
        Assert.IsType<A.Position>(Assert.Single(model.FindType("T")!.Attributes));
    }

    [Theory]
    [InlineData("namespace Shop;\n[diagram: Title(\"X\")]\nclass T {}")]
    [InlineData("class A {}\n[diagram: Title(\"X\")]\nclass T {}")]
    [InlineData("class T { [diagram: Title(\"X\")] int a; }")]
    public void FileListElsewhereIsIgnoredWithWarning(string rest)
    {
        var model = Parse(Using + rest);

        Assert.Null(model.File.Title);
        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0001", DiagnosticSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
    }

    // --- Boxes and notes -----------------------------------------------------------------

    [Fact]
    public void Position()
    {
        var position = Assert.IsType<A.Position>(OnType("[Position(40, -60)]"));
        Assert.Equal((40, -60), (position.X, position.Y));

        var named = Assert.IsType<A.Position>(OnType("[Position(y: 2, x: 1)]"));
        Assert.Equal((1, 2), (named.X, named.Y));
    }

    [Fact]
    public void SizeCollapsedColor()
    {
        var size = Assert.IsType<A.Size>(OnType("[Size(200, 120)]"));
        Assert.Equal((200, 120), (size.Width, size.Height));
        Assert.IsType<A.Collapsed>(OnType("[Collapsed]"));
        Assert.IsType<A.Collapsed>(OnType("[Collapsed()]"));
        Assert.Equal("#ffeecc80", Assert.IsType<A.Color>(OnType("[Color(\"#ffeecc80\")]")).Value);
    }

    [Fact]
    public void NoteOnTypeAndMember()
    {
        Assert.Equal("Aggregate root", Assert.IsType<A.Note>(OnType("[Note(\"Aggregate root\", 0, -40)]")).Text);
        Assert.Equal((5, 6), Assert.IsType<A.Note>(OnMember("[Note(\"x\", 5, 6)] public void Pay();")) is var n ? (n.X, n.Y) : default);
    }

    [Fact]
    public void HideAndShow()
    {
        Assert.IsType<A.Hide>(OnType("[Hide]"));
        Assert.IsType<A.Show>(OnMember("[Show] public int A { get; }"));
        Assert.IsType<A.Hide>(OnMember("[Hide] public event EventHandler Changed;"));
    }

    [Fact]
    public void DependencySettingsOnTypeMethodAndParameter()
    {
        Assert.IsType<A.ShowDependencies>(OnType("[ShowDependencies(DependencySource.All)]"));
        Assert.Equal(DependencySource.ReturnType, Assert.IsType<A.HideDependencies>(OnMember("[HideDependencies(sources: DependencySource.ReturnType)] public int M();")).Sources);
        var parameter = Assert.Single(Assert.Single(Parse($"{Using}class T {{ void M([ShowDependencies] Cart cart); }}").FindType("T")!.Members).Parameters);
        Assert.IsType<A.ShowDependencies>(Assert.Single(parameter.Attributes));
    }

    // --- Member edges ----------------------------------------------------------------

    [Theory]
    [InlineData("[Association]", AssociationKind.Association, null, null)]
    [InlineData("[Aggregation(\"1..*\")]", AssociationKind.Aggregation, "1..*", null)]
    [InlineData("[Composition(ownerMultiplicity: \"1\")]", AssociationKind.Composition, null, "1")]
    [InlineData("[Composition(null, \"0..1\")]", AssociationKind.Composition, null, "0..1")]
    public void EdgeKinds(string attribute, AssociationKind kind, string? multiplicity, string? owner)
    {
        var edge = Assert.IsType<A.EdgeKind>(OnMember($"{attribute} public List<Line> Lines {{ get; }}"));

        Assert.Equal((kind, multiplicity, owner), (edge.Kind, edge.Multiplicity, edge.OwnerMultiplicity));
    }

    [Theory]
    [InlineData("Label(10, -5)", null)]
    [InlineData("Label(x: 10, y: -5)", null)]
    [InlineData("Csd.Label(10, -5)", null)]
    [InlineData("Label(\"buyer\", 10, -5)", "CSD0014")]
    [InlineData("Label(text: \"buyer\", x: 10, y: -5)", "CSD0014")]
    [InlineData("Label(nameof(T), 10, -5)", "CSD0014")]
    [InlineData("Composition(ownerMultiplicity: \"1\")", "CSD0014")]
    public void Format02MemberAttributes(string attribute, string? code)
    {
        var model = Parse($"{Using}class T {{ [{attribute}] public Customer Customer {{ get; }} }}");

        Assert.Equal(code is null ? [] : [code], model.Diagnostics.Select(d => d.Code));
        if (Assert.Single(model.FindType("T")!.Members[0].Attributes) is A.Label label)
        {
            Assert.Equal((null, 10, -5), (label.Text, label.X, label.Y));
        }
    }

    [Theory]
    [InlineData("Label(\"t\", 1)")]
    [InlineData("Label(1)")]
    public void Format02LabelWithTooFewArgumentsIsInvalid(string attribute)
    {
        var model = Parse($"{Using}class T {{ [{attribute}] public Customer Customer {{ get; }} }}");

        Assert.Contains("CSD0006", model.Diagnostics.Select(d => d.Code));
    }

    [Fact]
    public void NoEdgeAndLabel()
    {
        Assert.IsType<A.NoEdge>(OnMember("[NoEdge] private Guid _id;"));
        var label = Assert.IsType<A.Label>(OnMember("[Label(\"buyer\", 10, -5)] public Customer Customer { get; }"));
        Assert.Equal(("buyer", 10, -5), (label.Text, label.X, label.Y));
    }

    [Fact]
    public void MemberRoute()
    {
        var member = Assert.Single(Parse($"{Using}class T {{ [Composition, From(Side.Right), To(Side.Left, 0.3), Draw(40, -60, 30)] public List<Line> Lines {{ get; }} }}").FindType("T")!.Members);

        var from = Assert.IsType<A.From>(member.Attributes[1]);
        Assert.Equal((null, Side.Right, 0.5), (from.Target, from.Side, from.At));
        var to = Assert.IsType<A.To>(member.Attributes[2]);
        Assert.Equal((Side.Left, 0.3), (to.Side, to.At));
        var draw = Assert.IsType<A.Draw>(member.Attributes[3]);
        Assert.Null(draw.Target);
        Assert.Equal([40, -60, 30], draw.Path);
    }

    [Fact]
    public void NestedTypeRouteAndNoEdge()
    {
        var model = Parse($"{Using}class T {{ [NoEdge] class A {{}} [From(Side.Bottom), Draw(20)] class B {{}} }}");

        Assert.IsType<A.NoEdge>(Assert.Single(model.FindType("T.A")!.Attributes));
        Assert.Equal([20], Assert.IsType<A.Draw>(model.FindType("T.B")!.Attributes[1]).Path);
    }

    // --- Type-level edges ------------------------------------------------------------

    [Theory]
    [InlineData("[Draw<IRepository<Order>>(30, 80)]")]
    [InlineData("[Draw(\"IRepository<Order>\", 30, 80)]")]
    [InlineData("[Draw(\"IRepository< Order >\", 30, 80)]")]
    [InlineData("[Csd.Draw<IRepository<Order>>(30, 80)]")]
    public void TypeLevelDrawFormsGiveTheSameTarget(string attribute)
    {
        var draw = Assert.IsType<A.Draw>(OnType(attribute));

        Assert.Equal("IRepository<Order>", draw.Target!.Text);
        Assert.Equal("Order", Assert.Single(draw.Target.Arguments).Name);
        Assert.Equal([30, 80], draw.Path);
    }

    [Theory]
    [InlineData("[Draw(nameof(IAuditable), 40)]")]
    [InlineData("[Draw<IAuditable>(40)]")]
    [InlineData("[Draw(\"IAuditable\", 40)]")]
    public void NameofTarget(string attribute)
    {
        Assert.Equal("IAuditable", Assert.IsType<A.Draw>(OnType(attribute)).Target!.Text);
    }

    [Fact]
    public void TypeLevelAnchors()
    {
        var from = Assert.IsType<A.From>(OnType("[From<IAggregateRoot>(Side.Bottom, 0.25)]"));
        Assert.Equal(("IAggregateRoot", Side.Bottom, 0.25), (from.Target!.Text, from.Side, from.At));
        var to = Assert.IsType<A.To>(OnType("[To(nameof(Shop.IAggregateRoot), Csd.Side.Top, position: 1)]"));
        Assert.Equal(("Shop.IAggregateRoot", Side.Top, 1.0), (to.Target!.Text, to.Side, to.At));
    }

    [Fact]
    public void NestedTypeTakesBothDrawForms()
    {
        var model = Parse($"{Using}class T {{ [Draw(\"IBase\", 10), Draw(20)] class N : IBase {{}} }}");

        var attributes = model.FindType("T.N")!.Attributes;
        Assert.Equal("IBase", Assert.IsType<A.Draw>(attributes[0]).Target!.Text);
        Assert.Null(Assert.IsType<A.Draw>(attributes[1]).Target);
        Assert.Empty(model.Diagnostics);
    }

    // --- Recognition (4.1) ---------------------------------------------------------

    [Theory]
    [InlineData("using Csd;", "[Hide]")]
    [InlineData("global using Csd;", "[Hide]")]
    [InlineData("", "[Csd.Hide]")]
    [InlineData("", "[global::Csd.Hide]")]
    [InlineData("using D = Csd;", "[D.Hide]")]
    [InlineData("using Csd;", "[HideAttribute]")]
    [InlineData("using D = Csd;", "[D::Hide]")]
    [InlineData("", "[Csd.HideAttribute]")]
    public void RecognisedForms(string usingLine, string attribute)
    {
        var model = Parse($"{usingLine}\n{attribute} class T {{}}");

        Assert.IsType<A.Hide>(Assert.Single(model.FindType("T")!.Attributes));
        Assert.Empty(model.Diagnostics);
    }

    [Fact]
    public void AliasInBlockNamespace()
    {
        var model = Parse("namespace Shop { using D = Csd; [D.Hide] class T {} }");

        Assert.IsType<A.Hide>(Assert.Single(model.FindType("Shop.T")!.Attributes));
    }

    [Fact]
    public void NamedTargetAndPosition()
    {
        var from = Assert.IsType<A.From>(OnType("[From(target: \"IBase\", side: Side.Top, position: 0.2)]"));

        Assert.Equal(("IBase", Side.Top, 0.2), (from.Target!.Text, from.Side, from.At));
        Assert.Equal(0.7, Assert.IsType<A.From>(OnMember("[From(Side.Left, position: 0.7)] public Line L { get; }")).At);
    }

    [Fact]
    public void UsingInEnclosingNamespaceCounts()
    {
        var model = Parse("namespace Shop { using Csd; [Hide] class T {} }\nnamespace Other { [Hide] class U {} }");

        Assert.Single(model.FindType("Shop.T")!.Attributes);
        Assert.Empty(model.FindType("Other.U")!.Attributes);
    }

    [Fact]
    public void UnqualifiedWithoutUsingIsIgnoredSilently()
    {
        var model = Parse("[Hide, Serializable] class T {}");

        Assert.Empty(model.FindType("T")!.Attributes);
        Assert.Empty(model.Diagnostics);
    }

    [Fact]
    public void OtherAttributesAreIgnoredSilently()
    {
        var model = Parse($"{Using}[Serializable, MyLib.Label(\"x\")] class T {{ [JsonIgnore] int a; }}");

        Assert.Empty(model.FindType("T")!.Attributes);
        Assert.Empty(model.Diagnostics);
    }

    [Theory]
    [InlineData("[Csd.Unknown] class T {}")]
    [InlineData("[Csd.Foo.Bar] class T {}")]
    public void UnknownQualifiedAttributeWarns(string text)
    {
        var model = Parse(text);

        Assert.Empty(model.FindType("T")!.Attributes);
        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0004", DiagnosticSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
    }

    [Fact]
    public void RecordParameterPropertyTargetGoesToSynthesizedProperty()
    {
        var type = Parse($"{Using}record Order([property: Composition] List<Line> Lines, [ShowDependencies] Clock clock);").FindType("Order")!;

        Assert.IsType<A.EdgeKind>(Assert.Single(type.Members.Single(m => m.Name == "Lines").Attributes));
        var constructor = type.Members.Single(m => m.Kind == MemberKind.Constructor);
        Assert.Empty(constructor.Parameters[0].Attributes);
        Assert.IsType<A.ShowDependencies>(Assert.Single(constructor.Parameters[1].Attributes));
    }

    [Fact]
    public void SharedDeclarationAttributesApplyToEveryDeclarator()
    {
        var members = Parse($"{Using}class T {{ [Hide] int a, b; }}").FindType("T")!.Members;

        Assert.All(members, m => Assert.IsType<A.Hide>(Assert.Single(m.Attributes)));
    }

    [Fact]
    public void PartialTypeAttributesComeFromAllParts()
    {
        var type = Parse($"{Using}[Position(1, 2)] partial class T {{}} [Color(\"red\")] partial class T {{}}").FindType("T")!;

        Assert.Equal([typeof(A.Position), typeof(A.Color)], type.Attributes.Select(a => a.GetType()));
    }

    // --- Placement (CSD0005) and arguments (CSD0006) -----------------------------------------

    [Theory]
    [InlineData("[diagram: Position(1, 2)]\nclass T {}")]
    [InlineData("[Title(\"x\")] class T {}")]
    [InlineData("class T { [Position(1, 2)] int a; }")]
    [InlineData("class T { [Composition] void M(); }")]
    [InlineData("class T { [Composition] event EventHandler E; }")]
    [InlineData("[Draw(40)] class T {}")]
    [InlineData("[NoEdge] class T {}")]
    [InlineData("class T { [Draw<IBase>(40)] int a; }")]
    [InlineData("class T { void M([Hide] int x); }")]
    [InlineData("enum T { [Composition] A }")]
    public void NotAllowedHere(string text)
    {
        var model = Parse(Using + text);

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0005", DiagnosticSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
        var invalid = model.File.Attributes.Concat(model.Types.SelectMany(t => t.Attributes.Concat(t.Members.SelectMany(m => m.Attributes.Concat(m.Parameters.SelectMany(p => p.Attributes))))));
        Assert.IsType<A.Invalid>(Assert.Single(invalid));
    }

    [Theory]
    [InlineData("[Position(1)]")]
    [InlineData("[Position(1, 2, 3)]")]
    [InlineData("[Position(\"1\", 2)]")]
    [InlineData("[Position(1.5, 2)]")]
    [InlineData("[Position(x: 1, z: 2)]")]
    [InlineData("[Position(1, x: 2)]")]
    [InlineData("[Size(0, 10)]")]
    [InlineData("[Hide(1)]")]
    [InlineData("[Color(Red)]")]
    [InlineData("[From<IBase>(Side.Middle)]")]
    [InlineData("[From<IBase>(Top)]")]
    [InlineData("[From<IBase>(DependencySource.All)]")]
    [InlineData("[Draw(\"IBase<\", 40)]")]
    [InlineData("[Draw<IBase, IOther>(40)]")]
    [InlineData("[Hide<IBase>]")]
    [InlineData("[Position(X = 1, Y = 2)]")]
    [InlineData("[Draw<IBase>(40, foo: 1)]")]
    [InlineData("[Draw(\"IBase\", 40, foo: 1)]")]
    [InlineData("[ShowDependencies(DependencySource.Parameter & DependencySource.ReturnType)]")]
    public void InvalidArguments(string attribute)
    {
        var model = Parse($"{Using}{attribute} class T : IBase {{}}");

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0006", DiagnosticSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
        var invalid = Assert.IsType<A.Invalid>(Assert.Single(model.FindType("T")!.Attributes));
        Assert.Equal(diagnostic.Message, invalid.Reason);
    }

    [Fact]
    public void EveryAttributeHasItsSourceRange()
    {
        var model = Parse($"{Using}[diagram: Title(\"x\")]\n[Position(1, 2), Csd.Size(3)]\nclass T {{ [Hide] int a; void M([ShowDependencies] int p); }}");

        var all = model.File.Attributes
            .Concat(model.Types.SelectMany(t => t.Attributes.Concat(t.Members.SelectMany(m => m.Attributes.Concat(m.Parameters.SelectMany(p => p.Attributes))))))
            .ToList();
        Assert.Equal(["Title", "Position", "Invalid", "Hide", "ShowDependencies"], all.Select(a => a.GetType().Name));
        Assert.All(all, a => Assert.Equal(a.Syntax.Span.Length, a.Source.End.Character - a.Source.Start.Character));
        Assert.Equal(new Csd.Core.Contracts.Range(new Position(2, 17), new Position(2, 28)), all[2].Source);
    }

    [Fact]
    public void InvalidKeepsSyntaxAndName()
    {
        var invalid = Assert.IsType<A.Invalid>(OnType("[PositionAttribute(1)]"));

        Assert.Equal("Position", invalid.Name);
        Assert.Equal("PositionAttribute(1)", invalid.Syntax.ToString());
    }

    // --- Catalog ---------------------------------------------------------------------

    [Fact]
    public void CatalogListsEveryAttributeOf4Point2()
    {
        Assert.Equal(24, DiagramAttributeCatalog.All.Count);
        Assert.Equal("Draw", DiagramAttributeCatalog.Find("DrawAttribute")!.Name);
        Assert.Null(DiagramAttributeCatalog.Find("Unknown"));
        Assert.Null(DiagramAttributeCatalog.Find("Attribute"));
        Assert.True(DiagramAttributeCatalog.Find("Note")!.Repeatable);
        Assert.Equal(AttributePlacement.AnyType, DiagramAttributeCatalog.Find("From")!.TargetPlacement);
    }
}
