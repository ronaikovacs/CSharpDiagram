using Csd.Core.Contracts;

namespace Csd.VisualStudio.Commands;

/// <summary>The engine requests of the conversion commands (EngineClient implements them).</summary>
public interface IConversionEngine
{
    Task<CreateResult> CreateAsync(CreateParams parameters, CancellationToken cancellationToken);

    Task<ConvertResult> AddTypesAsync(ConvertParams parameters, CancellationToken cancellationToken);

    Task<ConvertResult> UpdateAsync(ConvertParams parameters, CancellationToken cancellationToken);

    Task<SkeletonResult> SkeletonAsync(SkeletonParams parameters, CancellationToken cancellationToken);
}

/// <summary>One choice of a pick list: what is shown, a detail (e.g. a path) and whether it starts ticked.</summary>
public sealed record PickItem(string Label, string Detail, bool Picked);

/// <summary>An open .csd document: its text and version.</summary>
public sealed record OpenDocument(string Text, int Version);

/// <summary>Visual Studio as the conversion commands need it (Adapter; the methods are called on the UI thread).</summary>
public interface IConversionUi
{
    /// <summary>The folder sources are looked for in (D-70): the solution's folder if it holds the .csd, else the .csd's folder.</summary>
    string SourceRoot(string csdPath);

    /// <summary>The folder paths sent to the engine are relative to (the solution's folder), if any.</summary>
    string? SolutionFolder { get; }

    /// <summary>The texts of open documents by full path; unsaved changes count (they are what the user sees).</summary>
    IReadOnlyDictionary<string, string> OpenTexts();

    string? ActiveDiagram();

    IReadOnlyList<string> OpenDiagrams();

    /// <summary>The open document of a .csd, or <c>null</c> if it is not open.</summary>
    OpenDocument? Document(string csdPath);

    /// <summary>Applies all edits to the open document as one undo step; <c>false</c> if its version is no longer <paramref name="version"/>.</summary>
    Task<bool> ApplyEditsAsync(string csdPath, int version, IReadOnlyList<TextEdit> edits);

    string? SaveFile(string title, string defaultPath);

    /// <summary>One choice; the index, or <c>null</c> if cancelled.</summary>
    int? PickOne(string title, IReadOnlyList<PickItem> items);

    /// <summary>Several choices; the indexes, or <c>null</c> if cancelled.</summary>
    IReadOnlyList<int>? PickMany(string title, IReadOnlyList<PickItem> items);

    /// <summary>
    /// Writes a file and adds it to the project the command came from, where the project does not pick it up by itself;
    /// <c>false</c> if it was written but could not be added.
    /// </summary>
    bool CreateFile(string path, string text);

    void OpenDiagram(string path);

    /// <summary>A folder the user picks, starting at <paramref name="start"/>; <c>null</c> if cancelled.</summary>
    string? PickFolder(string title, string start);

    /// <summary>A yes/no question with a default of no; <c>true</c> for yes.</summary>
    bool Confirm(string question);

    /// <summary>Shows what is going on (status bar); <c>null</c> clears it.</summary>
    void Progress(string? text);

    void Info(string message);

    void Warning(string message);
}

/// <summary>
/// Create .csd, Add to Diagram, Update from Code and Add Referenced Type (port of conversionCommands.ts, T-0142).
/// Visual Studio and the engine are behind ports, so the flows are tested without either.
/// </summary>
public sealed class ConversionCommands
{
    private readonly IConversionEngine engine;
    private readonly IConversionUi ui;

    public ConversionCommands(IConversionEngine engine, IConversionUi ui)
    {
        this.engine = engine;
        this.ui = ui;
    }

    /// <summary>A new .csd from the selected files and folders, saved where the user says, then opened as a diagram.</summary>
    public async Task CreateAsync(IReadOnlyList<SelectedNode> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        var sources = await ReadSourcesAsync(items.Select(Folder).ToList());
        if (sources is null)
        {
            return;
        }

        var result = await WithProgressAsync("CSD: creating the diagram…", () => engine.CreateAsync(new CreateParams(sources), CancellationToken.None));
        var first = items[0];
        var place = Folder(first);
        var name = first.Kind == NodeKind.File ? Path.GetFileName(place) : Path.GetFileName(place.TrimEnd('\\'));
        // Next to the file or folder (as VS Code); inside a project's folder, so it is part of the project.
        var folder = first.Kind == NodeKind.Project ? place : Path.GetDirectoryName(place.TrimEnd('\\'))!;
        var target = ui.SaveFile("Save the new diagram", Path.Combine(folder, Conversion.SuggestedName(name, first.Kind != NodeKind.File)));
        if (target is null)
        {
            return;
        }

        if (!ui.CreateFile(target, result.Text))
        {
            ui.Warning($"CSD: {Path.GetFileName(target)} was saved but not added to the project; add it with Add → Existing Item.");
        }

        ui.OpenDiagram(target);
        Show(result.Diagnostics);
    }

    /// <summary>The selected types into the active diagram, the only open one, or one the user picks (D-73).</summary>
    public async Task AddToDiagramAsync(IReadOnlyList<SelectedNode> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        var target = Conversion.ChooseTarget(ui.ActiveDiagram(), ui.OpenDiagrams());
        var csd = target.Use;
        if (target.None)
        {
            ui.Info("CSD: open a diagram (.csd) first, then use Add to Diagram.");
            return;
        }

        if (csd is null)
        {
            var picked = ui.PickOne("Add to which diagram?", target.Pick.Select(p => new PickItem(Path.GetFileName(p), p, false)).ToList());
            if (picked is not { } index)
            {
                return;
            }

            csd = target.Pick[index];
        }

        var sources = await ReadSourcesAsync(items.Select(Folder).ToList());
        if (sources is not null)
        {
            await ConvertAsync(csd, sources, p => engine.AddTypesAsync(p, CancellationToken.None));
        }
    }

    /// <summary>T-0112: the named types declared in the solution, picked by the user, added to the diagram (one undo step).</summary>
    public async Task PullInAsync(string csd, IReadOnlyList<string> names)
    {
        var sources = await ReadSourcesAsync([ui.SourceRoot(csd)]);
        if (sources is null)
        {
            return;
        }

        var found = Conversion.DeclarationsOf(names, sources);
        if (found.Count == 0)
        {
            ui.Info($"CSD: no declaration of {string.Join(", ", names)} found in the solution's C# files.");
            return;
        }

        // A name declared in several files (partial parts, or different types) is shown per file; any of them adds the type.
        var picked = ui.PickMany("Add which types to the diagram?", found.Select(d => new PickItem(d.Name, d.Path, found.Count(f => f.Name == d.Name) == 1)).ToList());
        if (picked is null || picked.Count == 0)
        {
            return;
        }

        // All sources: a partial type's other parts (and the usings) live in other files; Types picks what is added.
        var types = picked.Select(i => found[i].Name).Distinct().ToList();
        await ConvertAsync(csd, sources, p => engine.AddTypesAsync(p with { Types = types }, CancellationToken.None));
    }

    /// <summary>The diagram's types updated from the solution's code (D-70, D-71).</summary>
    public async Task UpdateFromCodeAsync(string? csd)
    {
        if (csd is null)
        {
            ui.Info("CSD: open a diagram (.csd) first, then use Update from Code.");
            return;
        }

        var sources = await ReadSourcesAsync([ui.SourceRoot(csd)]);
        if (sources is not null)
        {
            await ConvertAsync(csd, sources, p => engine.UpdateAsync(p, CancellationToken.None));
        }
    }

    /// <summary>
    /// T-0117: one .cs per type of the diagram into a folder the user picks (csd-syntax 6.3, D-199, D-201); asks before overwriting.
    /// The text is the open document's (unsaved changes count), else the file's. Not undoable, as in VS Code.
    /// </summary>
    public async Task GenerateSkeletonAsync(string? csd)
    {
        if (csd is null)
        {
            ui.Info("CSD: open a diagram to generate C# from it.");
            return;
        }

        var text = ui.Document(csd)?.Text ?? File.ReadAllText(csd);
        var result = await WithProgressAsync("CSD: generating C#…", () => engine.SkeletonAsync(new SkeletonParams(new Uri(csd).AbsoluteUri, text), CancellationToken.None));
        if (result.Diagnostics.Count > 0)
        {
            var errors = result.Diagnostics.Count;
            ui.Warning($"CSD: the diagram has {(errors == 1 ? "an error" : $"{errors} errors")}; fix {(errors == 1 ? "it" : "them")} first. {result.Diagnostics[0].Message} (line {result.Diagnostics[0].Range.Start.Line + 1})");
            return;
        }

        if (result.Files.Count == 0)
        {
            ui.Info("CSD: the diagram has no types to generate.");
            return;
        }

        if (ui.PickFolder("Generate C# Skeleton into", Path.GetDirectoryName(csd)!) is not { } folder)
        {
            return;
        }

        if (result.Files.Any(f => !Conversion.SafePath(f.Path)))
        {
            throw new InvalidOperationException("the engine returned a file path outside the folder");
        }

        var files = result.Files.Select(f => (Path: Path.Combine(folder, f.Path.Replace('/', '\\')), f.Text)).ToList();
        var existing = files.Count(f => File.Exists(f.Path));
        if (existing > 0 && !ui.Confirm(Conversion.OverwriteQuestion(existing, files.Count)))
        {
            return;
        }

        var written = 0;
        var notAdded = new List<string>();
        try
        {
            foreach (var (path, fileText) in files)
            {
                if (!ui.CreateFile(path, fileText))
                {
                    notAdded.Add(Path.GetFileName(path));
                }

                written++;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ui.Warning($"CSD: wrote {written} of {files.Count} files, then: {error.Message}");
            return;
        }

        if (notAdded.Count > 0)
        {
            ui.Warning($"CSD: {notAdded.Count} of the files were written but not added to the project; add them with Add → Existing Item.");
        }

        ui.Info($"CSD: generated {(files.Count == 1 ? "1 file" : $"{files.Count} files")} in {folder}.");
    }

    /// <summary>For the engine, a project stands for its folder.</summary>
    private static string Folder(SelectedNode node) => node.Kind == NodeKind.Project ? Path.GetDirectoryName(node.Path)! : node.Path;

    private async Task ConvertAsync(string csd, IReadOnlyList<SourceFile> sources, Func<ConvertParams, Task<ConvertResult>> request)
    {
        if (ui.Document(csd) is not { } document)
        {
            ui.Info($"CSD: open {Path.GetFileName(csd)} first.");
            return;
        }

        var result = await WithProgressAsync("CSD: updating the diagram…", () => request(new ConvertParams(new Uri(csd).AbsoluteUri, document.Version, document.Text, sources)));
        if (result.Edits.Count > 0 && !await ui.ApplyEditsAsync(csd, document.Version, result.Edits))
        {
            ui.Warning("CSD: the diagram changed while it was being updated; try again.");
            return;
        }

        Show(result.Diagnostics);
    }

    /// <summary>The .cs files of the items (folders searched, D-70), from open documents first, then from disk; <c>null</c> if none.</summary>
    private async Task<IReadOnlyList<SourceFile>?> ReadSourcesAsync(IReadOnlyList<string> items)
    {
        var open = ui.OpenTexts();
        var root = ui.SolutionFolder;
        ui.Progress("CSD: reading the C# files…");
        IReadOnlyList<string> files;
        bool truncated;
        IReadOnlyList<SourceFile> sources;
        var unreadable = new List<string>();
        try
        {
            (files, truncated, sources) = await Task.Run(() =>
            {
                var (limited, more) = Conversion.LimitFiles(Conversion.FindSources(items));
                var read = new List<SourceFile>();
                foreach (var file in limited)
                {
                    try
                    {
                        read.Add(new SourceFile(Conversion.RelativePath(root, file), open.TryGetValue(file, out var text) ? text : File.ReadAllText(file)));
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                    {
                        unreadable.Add(Path.GetFileName(file));
                    }
                }

                return (limited, more, (IReadOnlyList<SourceFile>)read);
            });
        }
        finally
        {
            ui.Progress(null);
        }

        if (unreadable.Count > 0)
        {
            ui.Warning($"CSD: could not read {string.Join(", ", unreadable.Take(5))}{(unreadable.Count > 5 ? $" and {unreadable.Count - 5} more" : "")}; left out.");
        }

        if (truncated)
        {
            ui.Warning($"CSD: more than {Conversion.MaxSourceFiles} C# files; only the first {Conversion.MaxSourceFiles} are read.");
        }

        if (sources.Count == 0)
        {
            ui.Info("CSD: no C# files (.cs) found.");
            return null;
        }

        return sources;
    }

    private async Task<T> WithProgressAsync<T>(string text, Func<Task<T>> work)
    {
        ui.Progress(text);
        try
        {
            return await work();
        }
        finally
        {
            ui.Progress(null);
        }
    }

    private void Show(IReadOnlyList<Diagnostic> diagnostics)
    {
        var (warnings, infos) = Conversion.MessagesOf(diagnostics);
        if (warnings.Count > 0)
        {
            ui.Warning("CSD: " + string.Join(" ", warnings));
        }

        if (infos.Count > 0)
        {
            ui.Info("CSD: " + string.Join(" ", infos));
        }
    }
}
