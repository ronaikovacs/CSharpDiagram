using Csd.Core.Contracts;
using Csd.VisualStudio.Commands;
using Range = Csd.Core.Contracts.Range;

namespace Csd.VisualStudio.Tests;

/// <summary>The conversion commands' flows with Visual Studio and the engine faked (T-0142).</summary>
public sealed class ConversionCommandsTests : IDisposable
{
    private static readonly Range Origin = new(new Position(0, 0), new Position(0, 0));
    private readonly TempFolder temp = new();
    private readonly FakeEngine engine = new();
    private readonly FakeUi ui;

    public ConversionCommandsTests()
    {
        ui = new FakeUi(temp.Path);
        temp.Write("Shop/Order.cs", "class Order { }");
        temp.Write("Shop/Customer.cs", "class Customer { Order o; }");
    }

    private ConversionCommands Commands => new(engine, ui);

    private string Csd => Path.Combine(temp.Path, "d.csd");

    public void Dispose() => temp.Dispose();

    [Fact]
    public async Task Create_saves_under_the_suggested_name_and_opens_the_diagram()
    {
        await Commands.CreateAsync([new SelectedNode(Path.Combine(temp.Path, "Shop"), NodeKind.Folder)]);

        Assert.Equal(Path.Combine(temp.Path, "Shop.csd"), ui.SaveDefault);
        Assert.Equal(["Shop/Customer.cs", "Shop/Order.cs"], engine.Create!.Sources.Select(s => s.Path));
        Assert.Equal(("saved.csd", "created"), ui.Created);
        Assert.Equal("saved.csd", ui.Opened);
        Assert.Equal(["CSD: note"], ui.Infos);
    }

    [Fact]
    public async Task Create_from_a_project_reads_its_folder_and_cancelling_the_save_writes_nothing()
    {
        ui.SaveAnswer = null;

        await Commands.CreateAsync([new SelectedNode(Path.Combine(temp.Path, "Shop", "Shop.csproj"), NodeKind.Project)]);

        Assert.Equal(Path.Combine(temp.Path, "Shop", "Shop.csd"), ui.SaveDefault);
        Assert.Equal(2, engine.Create!.Sources.Count);
        Assert.Null(ui.Created);
    }

    [Fact]
    public async Task Without_cs_files_nothing_is_sent()
    {
        await Commands.CreateAsync([new SelectedNode(Path.Combine(temp.Path, "Shop", "readme.txt"), NodeKind.File)]);

        Assert.Null(engine.Create);
        Assert.Equal(["CSD: no C# files (.cs) found."], ui.Infos);
    }

    [Fact]
    public async Task Add_needs_an_open_diagram_and_asks_which_when_several_are_open()
    {
        var order = new SelectedNode(Path.Combine(temp.Path, "Shop", "Order.cs"), NodeKind.File);
        await Commands.AddToDiagramAsync([order]);
        Assert.Equal(["CSD: open a diagram (.csd) first, then use Add to Diagram."], ui.Infos);

        ui.Diagrams.AddRange(["x.csd", Csd]);
        ui.Documents[Csd] = new OpenDocument("text", 7);
        ui.PickOneAnswer = 1;
        await Commands.AddToDiagramAsync([order]);

        Assert.Equal(["x.csd", Csd], ui.PickedFrom.Select(p => p.Detail));
        Assert.Equal((7, "text"), (engine.Convert!.DocumentVersion, engine.Convert.Text));
        Assert.Equal(["Order.cs"], engine.Convert.Sources.Select(s => Path.GetFileName(s.Path)));
        Assert.Equal((Csd, 7, 1), ui.Applied);
    }

    [Fact]
    public async Task A_diagram_changed_during_the_request_is_not_edited()
    {
        ui.Active = Csd;
        ui.Documents[Csd] = new OpenDocument("text", 7);
        ui.ApplyResult = false;

        await Commands.AddToDiagramAsync([new SelectedNode(Path.Combine(temp.Path, "Shop"), NodeKind.Folder)]);

        Assert.Equal(["CSD: the diagram changed while it was being updated; try again."], ui.Warnings);
        Assert.Empty(ui.Infos);
    }

    [Fact]
    public async Task Update_reads_the_source_root_and_prefers_open_documents()
    {
        ui.Documents[Csd] = new OpenDocument("text", 3);
        ui.Texts[Path.Combine(temp.Path, "Shop", "Order.cs")] = "class Order { int unsaved; }";

        await Commands.UpdateFromCodeAsync(Csd);

        Assert.Equal("update", engine.Method);
        Assert.Contains(engine.Convert!.Sources, s => s.Text.Contains("unsaved"));
        Assert.Equal(new Uri(Csd).AbsoluteUri, engine.Convert.Uri);
    }

    [Fact]
    public async Task Update_without_a_diagram_says_so()
    {
        await Commands.UpdateFromCodeAsync(null);

        Assert.Null(engine.Convert);
        Assert.Single(ui.Infos);
    }

    [Fact]
    public async Task Pull_in_ticks_names_declared_once_and_sends_the_chosen_types()
    {
        temp.Write("Shop/Order2.cs", "partial class Order { }");
        ui.Documents[Csd] = new OpenDocument("text", 1);
        ui.PickManyAnswer = [0, 2];

        await Commands.PullInAsync(Csd, ["Order", "Customer"]);

        Assert.Equal([("Order", false), ("Order", false), ("Customer", true)], ui.PickedFrom.Select(p => (p.Label, p.Picked)));
        Assert.Equal(["Order", "Customer"], engine.Convert!.Types);
        Assert.Equal(3, engine.Convert.Sources.Count);
    }

    [Fact]
    public async Task An_unreadable_file_is_left_out_with_a_warning()
    {
        using (File.Open(Path.Combine(temp.Path, "Shop", "Order.cs"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Commands.CreateAsync([new SelectedNode(Path.Combine(temp.Path, "Shop"), NodeKind.Folder)]);
        }

        Assert.Equal(["Shop/Customer.cs"], engine.Create!.Sources.Select(s => s.Path));
        Assert.Equal(["CSD: could not read Order.cs; left out."], ui.Warnings);
    }

    [Fact]
    public async Task Pull_in_of_unknown_names_says_so()
    {
        await Commands.PullInAsync(Csd, ["Nowhere"]);

        Assert.Null(engine.Convert);
        Assert.Equal(["CSD: no declaration of Nowhere found in the solution's C# files."], ui.Infos);
    }

    [Fact]
    public async Task Skeleton_writes_every_file_into_the_picked_folder()
    {
        File.WriteAllText(Csd, "from disk");
        ui.FolderAnswer = Path.Combine(temp.Path, "out");

        await Commands.GenerateSkeletonAsync(Csd);

        Assert.Equal("from disk", engine.SkeletonRequest!.Text);
        Assert.Equal(temp.Path, ui.FolderStart);
        Assert.Equal([Path.Combine(temp.Path, "out", "Shop", "Order.cs"), Path.Combine(temp.Path, "out", "Customer.cs")], ui.Written);
        Assert.Null(ui.Asked);
        Assert.Equal("class Order { }", ui.Contents[Path.Combine(temp.Path, "out", "Shop", "Order.cs")]);
        Assert.Equal([$"CSD: generated 2 files in {Path.Combine(temp.Path, "out")}."], ui.Infos);
    }

    [Fact]
    public async Task Skeleton_uses_the_open_text_and_asks_before_overwriting()
    {
        ui.Documents[Csd] = new OpenDocument("unsaved", 4);
        ui.FolderAnswer = temp.Path;
        temp.Write("Customer.cs", "old");

        await Commands.GenerateSkeletonAsync(Csd);

        Assert.Equal("unsaved", engine.SkeletonRequest!.Text);
        Assert.Equal("2 files already exist (of 2 to generate). Overwrite them?", ui.Asked);
        Assert.Empty(ui.Written);

        ui.ConfirmAnswer = true;
        await Commands.GenerateSkeletonAsync(Csd);
        Assert.Equal(2, ui.Written.Count);
    }

    [Fact]
    public async Task Skeleton_stops_on_errors_on_no_types_and_on_a_cancelled_folder()
    {
        ui.Documents[Csd] = new OpenDocument("text", 1);
        engine.Skeleton = new SkeletonResult([], [new Diagnostic(Origin, DiagnosticSeverity.Error, "CS1002", "; expected")]);
        await Commands.GenerateSkeletonAsync(Csd);
        Assert.Equal(["CSD: the diagram has an error; fix it first. ; expected (line 1)"], ui.Warnings);
        Assert.Null(ui.FolderStart);

        engine.Skeleton = new SkeletonResult([], []);
        await Commands.GenerateSkeletonAsync(Csd);
        Assert.Equal(["CSD: the diagram has no types to generate."], ui.Infos);

        engine.Skeleton = new SkeletonResult([new GeneratedFile("A.cs", "")], []);
        await Commands.GenerateSkeletonAsync(Csd);
        Assert.Empty(ui.Written);
        await Commands.GenerateSkeletonAsync(null);
        Assert.Equal("CSD: open a diagram to generate C# from it.", ui.Infos.Last());
    }

    [Fact]
    public async Task Files_not_added_to_the_project_give_one_warning()
    {
        ui.Documents[Csd] = new OpenDocument("text", 1);
        ui.FolderAnswer = Path.Combine(temp.Path, "out");
        ui.AddResult = false;

        await Commands.GenerateSkeletonAsync(Csd);

        Assert.Equal(["CSD: 2 of the files were written but not added to the project; add them with Add → Existing Item."], ui.Warnings);
    }

    [Fact]
    public async Task Skeleton_refuses_paths_outside_the_folder()
    {
        ui.Documents[Csd] = new OpenDocument("text", 1);
        ui.FolderAnswer = temp.Path;
        engine.Skeleton = new SkeletonResult([new GeneratedFile("../evil.cs", "")], []);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Commands.GenerateSkeletonAsync(Csd));
        Assert.Empty(ui.Written);
    }

    private sealed class FakeEngine : IConversionEngine
    {
        public CreateParams? Create { get; private set; }

        public ConvertParams? Convert { get; private set; }

        public string? Method { get; private set; }

        private static readonly Diagnostic Note = new(Origin, DiagnosticSeverity.Info, "CSD0200", "note");

        public Task<CreateResult> CreateAsync(CreateParams parameters, CancellationToken cancellationToken)
        {
            Create = parameters;
            return Task.FromResult(new CreateResult("created", [Note]));
        }

        public SkeletonResult Skeleton { get; set; } = new([new GeneratedFile("Shop/Order.cs", "class Order { }"), new GeneratedFile("Customer.cs", "class Customer { }")], []);

        public SkeletonParams? SkeletonRequest { get; private set; }

        public Task<SkeletonResult> SkeletonAsync(SkeletonParams parameters, CancellationToken cancellationToken)
        {
            SkeletonRequest = parameters;
            return Task.FromResult(Skeleton);
        }

        public Task<ConvertResult> AddTypesAsync(ConvertParams parameters, CancellationToken cancellationToken) => Record("addTypes", parameters);

        public Task<ConvertResult> UpdateAsync(ConvertParams parameters, CancellationToken cancellationToken) => Record("update", parameters);

        private Task<ConvertResult> Record(string method, ConvertParams parameters)
        {
            (Method, Convert) = (method, parameters);
            return Task.FromResult(new ConvertResult(parameters.DocumentVersion, [new TextEdit(Origin, "x")], []));
        }
    }

    private sealed class FakeUi(string root) : IConversionUi
    {
        public List<string> Diagrams { get; } = [];

        public Dictionary<string, OpenDocument> Documents { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, string> Texts { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Infos { get; } = [];

        public List<string> Warnings { get; } = [];

        public string? Active { get; set; }

        public string? SaveAnswer { get; set; } = "saved.csd";

        public string? SaveDefault { get; private set; }

        public int? PickOneAnswer { get; set; }

        public IReadOnlyList<int>? PickManyAnswer { get; set; }

        public IReadOnlyList<PickItem> PickedFrom { get; private set; } = [];

        public (string, string)? Created { get; private set; }

        public string? Opened { get; private set; }

        public bool ApplyResult { get; set; } = true;

        public (string, int, int)? Applied { get; private set; }

        public string? SolutionFolder => root;

        public string SourceRoot(string csdPath) => root;

        public IReadOnlyDictionary<string, string> OpenTexts() => Texts;

        public string? ActiveDiagram() => Active;

        public IReadOnlyList<string> OpenDiagrams() => Diagrams;

        public OpenDocument? Document(string csdPath) => Documents.TryGetValue(csdPath, out var d) ? d : null;

        public Task<bool> ApplyEditsAsync(string csdPath, int version, IReadOnlyList<TextEdit> edits)
        {
            Applied = (csdPath, version, edits.Count);
            return Task.FromResult(ApplyResult);
        }

        public string? SaveFile(string title, string defaultPath)
        {
            SaveDefault = defaultPath;
            return SaveAnswer;
        }

        public int? PickOne(string title, IReadOnlyList<PickItem> items)
        {
            PickedFrom = items;
            return PickOneAnswer;
        }

        public IReadOnlyList<int>? PickMany(string title, IReadOnlyList<PickItem> items)
        {
            PickedFrom = items;
            return PickManyAnswer;
        }

        public bool AddResult { get; set; } = true;

        public bool CreateFile(string path, string text)
        {
            Created = (path, text);
            Written.Add(path);
            Contents[path] = text;
            return AddResult;
        }

        public Dictionary<string, string> Contents { get; } = [];

        public List<string> Written { get; } = [];

        public string? FolderAnswer { get; set; }

        public string? FolderStart { get; private set; }

        public bool ConfirmAnswer { get; set; }

        public string? Asked { get; private set; }

        public string? PickFolder(string title, string start)
        {
            FolderStart = start;
            return FolderAnswer;
        }

        public bool Confirm(string question)
        {
            Asked = question;
            return ConfirmAnswer;
        }

        public void OpenDiagram(string path) => Opened = path;

        public void Progress(string? text)
        {
        }

        public void Info(string message) => Infos.Add(message);

        public void Warning(string message) => Warnings.Add(message);
    }
}
