using System.Text.Json;
using System.Text.Json.Serialization;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Editing;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary>
/// Every edit kind on the AbstractFactory fixture: the expected texts live in <c>AbstractFactory.edits.json</c> (generated with
/// <c>CSD_UPDATE_GOLDEN=1</c>, diffs reviewed by hand), and each edit is rendered again to check the intended change (round trip).
/// </summary>
public class GoldenEditTests
{
    private const string EditsFile = "AbstractFactory.edits.json";
    private const string Ns = "Examples.AbstractFactory.";
    private const string Factory = Ns + "IGuiFactory";
    private const string Application = Ns + "Application";
    private const string Association = "association:" + Ns + "Application::_factory";
    private const string Aggregation = "aggregation:" + Ns + "Application::_button";
    private const string Realization = "realization:" + Ns + "WinFactory->IGuiFactory";

    private static readonly JsonSerializerOptions Indented = new(ContractJson.Options) { WriteIndented = true };

    private static readonly string Original = File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd")).Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>One case per edit kind, with the check made on the re-rendered model.</summary>
    private static readonly (string Name, CanvasEdit Edit, Action<DiagramModel> Check)[] Cases =
    [
        ("moveBox", new MoveBoxEdit(Factory, 540, 60), m => Assert.Equal((540d, 60d), (Box(m, Factory).Bounds.X, Box(m, Factory).Bounds.Y))),
        ("resizeBox", new ResizeBoxEdit(Factory, 260, 120), m => Assert.Equal((260d, 120d, true), (Box(m, Factory).Bounds.Width, Box(m, Factory).Bounds.Height, Box(m, Factory).Sized))),
        ("resetSize", new ResetSizeEdit(Application), m => Assert.False(Box(m, Application).Sized)),
        ("setCollapsed", new SetCollapsedEdit(Factory, true), m => Assert.True(Box(m, Factory).Collapsed)),
        ("setColor", new SetColorEdit(Factory, "#FFE4B5"), m => Assert.Equal("#ffe4b5", Box(m, Factory).Fill, ignoreCase: true)),
        ("setColor-remove", new SetColorEdit(Ns + "WinFactory"), m => Assert.Null(Box(m, Ns + "WinFactory").Fill)),
        ("addNote", new AddNoteEdit(Application, "New note", 40, 400), m => Assert.Contains(m.Notes, n => n.Text == "New note" && n.Owner == Application)),
        ("moveNote", new MoveNoteEdit("note:file#0", 880, 700), m => Assert.Equal((880d, 700d), (Note(m, "note:file#0").Bounds.X, Note(m, "note:file#0").Bounds.Y))),
        ("setNoteText", new SetNoteTextEdit("note:" + Factory + "#0", "Factory"), m => Assert.Equal("Factory", Note(m, "note:" + Factory + "#0").Text)),
        ("deleteNote", new DeleteNoteEdit("note:" + Factory + "#0"), m => Assert.DoesNotContain(m.Notes, n => n.Owner == Factory)),
        ("setAnchor", new SetAnchorEdit(Association, AnchorEnd.To, Side.Bottom, 0.25), m => Assert.Equal(new Anchor(Side.Bottom, 0.25, true), Edge(m, Association).To)),
        ("resetAnchor", new ResetAnchorEdit(Realization, AnchorEnd.From), m => Assert.False(Edge(m, Realization).From.Fixed)),
        ("resetRoute", new ResetRouteEdit(Aggregation), m => Assert.Null(Edge(m, Aggregation).Route)),
        ("moveLabel", new MoveLabelEdit(Association, 400, 60), m => Assert.Contains(Edge(m, Association).Labels, l => l.Role == LabelRole.RoleName && l.Moved)),
        ("setEdgeKind", new SetEdgeKindEdit(Association, MemberEdgeKind.Composition), m => Assert.Equal(EdgeKind.Composition, m.Edges.Single(e => e.Member == Application + "::_factory").Kind)),
        ("rerouteEdge", new RerouteEdgeEdit(Association, [new(300, 93.28), new(340, 93.28), new(340, 180), new(560, 180), new(560, 120)]), m =>
        {
            var points = Edge(m, Association).Points;
            Assert.True(Math.Abs(points[2].X - 340) < 1 && Math.Abs(points[2].Y - 180) < 1, $"{points[2]}"); // whole numbers from a fractional start
            Assert.True(Math.Abs(points[^1].X - 560) < 0.5 && Math.Abs(points[^1].Y - 120) < 0.5, $"{points[^1]}"); // anchor positions have 3 decimals
        }),
        ("hide", new HideEdit(Application + "::CreateUI()"), m => Assert.Contains(m.Hidden, h => h.Id == Application + "::CreateUI()")),
        ("show", new BatchEdit([new HideEdit(Ns + "AppConfig"), new ShowEdit(Ns + "AppConfig")]), m => Assert.Contains(m.Boxes, b => b.Id == Ns + "AppConfig")),
        ("setTitle", new SetTitleEdit("Widgets"), m => Assert.Equal("Widgets", m.Title)),
        ("setTemplateBoxes", new SetTemplateBoxesEdit(true), m => Assert.True(m.Settings.TemplateBoxes)),
        ("setMemberStyle", new SetMemberStyleEdit(MemberStyle.CSharp), m => Assert.Equal(MemberStyle.CSharp, m.Settings.MemberStyle)),
        ("setDependencies", new SetDependenciesEdit([DependencySourceKind.Parameter, DependencySourceKind.ReturnType]), m =>
            Assert.Equal([DependencySourceKind.Parameter, DependencySourceKind.ReturnType], m.Settings.Dependencies)),
        ("setScope", new SetScopeEdit([Ns + "*"], [Ns + "AppConfig"]), m => Assert.Equal([Ns + "AppConfig"], m.Settings.Exclude)),
        ("setAccess", new SetAccessEdit(Application + "::_factory", Access.Protected), m => Assert.Equal(Access.Protected, Edge(m, Association).Access)),
        ("setTypeKind", new SetTypeKindEdit(Application, TypeShape.AbstractClass), m => Assert.Equal(TypeShape.AbstractClass, Box(m, Application).Shape)),
        ("renameMember", new RenameMemberEdit(Application + "::_factory", "_guiFactory"), m => Assert.Contains(m.Edges, e => e.Member == Application + "::_guiFactory")),
        ("setMultiplicity", new SetMultiplicityEdit(Application + "::_button", Multiplicity.Many), m =>
            Assert.Contains(Edge(m, Aggregation).Labels, l => l.Role == LabelRole.Multiplicity && l.Text == "*")),
        ("addMember", new AddMemberEdit(Application, new MemberSpec(MemberSpecKind.Property, "Checkboxes", Access.Public, "ICheckbox", Multiplicity.Many, Accessors: PropertyAccessors.Get), MemberEdgeKind.Aggregation), m =>
            Assert.Contains(m.Edges, e => e.Member == Application + "::Checkboxes" && e.Kind == EdgeKind.Aggregation)),
        ("editMember", new EditMemberEdit(Application + "::CreateUI()", new MemberSpec(MemberSpecKind.Method, "BuildUI", Access.Protected, "void", Modifier: MemberModifier.Virtual, Parameters: [])), m =>
            Assert.Contains(Box(m, Application).Compartments.SelectMany(c => c.Lines), l => l.Id == Application + "::BuildUI()")),
        ("addMember constructor", new AddMemberEdit(Application, new MemberSpec(MemberSpecKind.Constructor, "Application", Access.Public, Parameters: [])), m =>
            Assert.Contains(Box(m, Application).Compartments.SelectMany(c => c.Lines), l => l.Id == Application + "::Application()" && l.Spec?.Kind == MemberSpecKind.Constructor)),
        ("editMember constructor", new EditMemberEdit(Application + "::Application(IGuiFactory)", new MemberSpec(MemberSpecKind.Constructor, "Application", Access.Protected,
            Parameters: [new ParameterSpec("factory", "IGuiFactory"), new ParameterSpec("theme", "string")])), m =>
            Assert.Contains(Box(m, Application).Compartments.SelectMany(c => c.Lines), l => l.Id == Application + "::Application(IGuiFactory,string)" && l.Access == Access.Protected)),
        ("deleteMember", new DeleteMemberEdit(Application + "::Paint()"), m =>
            Assert.DoesNotContain(Box(m, Application).Compartments.SelectMany(c => c.Lines), l => l.Id == Application + "::Paint()")),
        ("setQualifier", new SetQualifierEdit(Application + "::_button", [new QualifierPart("string", "id"), new QualifierPart("int", "page")]), m =>
            Assert.Equal(["id : string", "page : int"], Edge(m, Aggregation).Qualifier!.Lines)),
        ("addBaseType", new AddBaseTypeEdit(Ns + "AppConfig", Ns + "IButton"), m =>
            Assert.Contains(m.Edges, e => e.Kind == EdgeKind.Realization && e.Source == Ns + "AppConfig" && e.Target == Ns + "IButton")),
        ("addType", new AddTypeEdit(NewTypeShape.AbstractClass, "Widget", 40, 600), m =>
            Assert.Equal((40d, 600d, true), (Box(m, Ns + "Widget").Bounds.X, Box(m, Ns + "Widget").Bounds.Y, Box(m, Ns + "Widget").Header.Italic))),
        ("removeBaseType", new RemoveBaseTypeEdit(Realization), m =>
            Assert.DoesNotContain(m.Edges, e => e.Id == Realization)),
        ("deleteType", new DeleteTypeEdit(Ns + "ICheckbox"), m =>
            Assert.True(m.Boxes.All(b => b.Id != Ns + "ICheckbox") && m.Edges.All(e => e.Target != Ns + "ICheckbox"))),
        ("setTypeParameters", new SetTypeParametersEdit(Ns + "IButton", [new TypeParameterChange("T", null, "class")]), m => Assert.Contains(m.Boxes, b => b.Id == Ns + "IButton`1")),
        ("renameType", new RenameTypeEdit(Ns + "IButton", "IControl"), m =>
            Assert.True(m.Boxes.Any(b => b.Id == Ns + "IControl") && m.Edges.Any(e => e.Target == Ns + "IControl" && e.Kind == EdgeKind.Realization))),
        ("arrange", new ArrangeEdit([Ns + "IGuiFactory", Ns + "WinFactory", Ns + "MacFactory"]), m =>
            Assert.True(Box(m, Ns + "IGuiFactory").Bounds.Y + Box(m, Ns + "IGuiFactory").Bounds.Height <= Box(m, Ns + "WinFactory").Bounds.Y)),
        ("batch", new BatchEdit([new MoveBoxEdit(Ns + "WinFactory", 400, 260), new MoveBoxEdit(Ns + "MacFactory", 680, 260)]), m =>
            Assert.Equal((400d, 680d), (Box(m, Ns + "WinFactory").Bounds.X, Box(m, Ns + "MacFactory").Bounds.X))),
    ];

    public static TheoryData<string> Names => [.. Cases.Select(c => c.Name)];

    private static Box Box(DiagramModel m, string id) => m.Boxes.Single(b => b.Id == id);

    private static Note Note(DiagramModel m, string id) => m.Notes.Single(n => n.Id == id);

    private static Edge Edge(DiagramModel m, string id) => m.Edges.Single(e => e.Id == id);

    private static DiagramModel Render(string text) => DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model;

    private static Dictionary<string, Golden> Goldens()
    {
        var path = Fixtures.PathOf(EditsFile);
        if (Environment.GetEnvironmentVariable("CSD_UPDATE_GOLDEN") == "1")
        {
            var generated = Cases.Select(c => new Golden(c.Name, c.Edit, Apply(Original, c.Edit))).ToList();
            File.WriteAllText(path, JsonSerializer.Serialize(generated, Indented).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n");
        }

        return JsonSerializer.Deserialize<List<Golden>>(File.ReadAllText(path), ContractJson.Options)!.ToDictionary(g => g.Name);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void TextMatchesTheGoldenFile(string name)
    {
        var golden = Goldens()[name];
        var edit = Cases.Single(c => c.Name == name).Edit;

        Assert.Equal(golden.Edit, edit, CanvasEditComparer.Instance);
        Assert.Equal(golden.Expected, Apply(Original, edit));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void RoundTripThroughDiagram(string name)
    {
        var (_, edit, check) = Cases.Single(c => c.Name == name);

        check(Render(Apply(Original, edit)));
    }

    [Fact]
    public void GoldenFileCoversEveryEditKind()
    {
        var kinds = typeof(CanvasEdit).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), false).Cast<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToHashSet();

        static IEnumerable<CanvasEdit> Flatten(CanvasEdit e) => e is BatchEdit b ? b.Edits.SelectMany(Flatten).Prepend(e) : [e];
        Assert.Subset(Cases.SelectMany(c => Flatten(c.Edit)).Select(e => e.GetType()).ToHashSet(), kinds);
    }

    [Fact]
    public void BatchGivesOneSetOfNonOverlappingEdits()
    {
        var batch = new BatchEdit([new MoveBoxEdit(Factory, 1, 2), new SetColorEdit(Factory, "#000000"), new MoveBoxEdit(Ns + "AppConfig", 3, 4)]);

        var outcome = EditApplier.Apply(Original, batch, Settings, TextMetrics.Default);

        Assert.Null(outcome.Error);
        var result = ApplyEdits(Original, outcome.Edits); // checks order and overlap
        Assert.Contains("[Position(1, 2), Color(\"#000000\")]", result, StringComparison.Ordinal);
        Assert.Contains("Position(3, 4)", result, StringComparison.Ordinal);
    }

    [Fact]
    public void BatchSeesTheTextLeftByThePreviousEdit()
    {
        // The second edit addresses the note the first one created.
        var batch = new BatchEdit([new AddNoteEdit(Application, "a", 0, 0), new SetNoteTextEdit("note:" + Application + "#1", "b")]);

        Assert.Contains(Render(Apply(Original, batch)).Notes, n => n.Text == "b");
    }

    [Fact]
    public void AFailingSubEditFailsTheWholeBatch()
    {
        var batch = new BatchEdit([new MoveBoxEdit(Factory, 1, 2), new MoveBoxEdit(Ns + "Nope", 1, 2)]);

        var outcome = EditApplier.Apply(Original, batch, Settings, TextMetrics.Default);

        Assert.Empty(outcome.Edits);
        Assert.Equal(ErrorCodes.InvalidEdit, outcome.Error?.Code);
    }

    [Fact]
    public void AnEmptyBatchChangesNothing()
    {
        Assert.Empty(EditApplier.Apply(Original, new BatchEdit([]), Settings, TextMetrics.Default).Edits);
    }

    private sealed record Golden(string Name, CanvasEdit Edit, string Expected);

    /// <summary>Compares edits by their JSON, since records with lists compare lists by reference.</summary>
    private sealed class CanvasEditComparer : IEqualityComparer<CanvasEdit>
    {
        public static CanvasEditComparer Instance { get; } = new();

        public bool Equals(CanvasEdit? x, CanvasEdit? y) => JsonSerializer.Serialize(x, ContractJson.Options) == JsonSerializer.Serialize(y, ContractJson.Options);

        public int GetHashCode(CanvasEdit obj) => JsonSerializer.Serialize(obj, ContractJson.Options).GetHashCode(StringComparison.Ordinal);
    }
}
