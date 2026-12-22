using System.Text.RegularExpressions;
using Csd.Core.Contracts;

namespace Csd.VisualStudio.Commands;

/// <summary>The answer of <see cref="Conversion.ChooseTarget"/>: use a diagram, let the user pick one, or none is open.</summary>
public sealed record Target(string? Use, IReadOnlyList<string> Pick)
{
    public bool None => Use is null && Pick.Count == 0;
}

/// <summary>One declaration of a referenced type in a source file (T-0112).</summary>
public sealed record Declaration(string Name, string Path);

/// <summary>
/// The conversion commands' helpers without Visual Studio (port of the VS Code extension's conversion.ts, T-0142):
/// which diagram gets new types (D-73), the suggested name of a new .csd, the source file limit and search (D-70),
/// diagnostics as messages, declarations of referenced types (T-0112), and the skeleton's path check and question (T-0117).
/// </summary>
public static class Conversion
{
    /// <summary>At most this many .cs files are sent to the engine (D-70).</summary>
    public const int MaxSourceFiles = 5000;

    /// <summary>Folders never searched for .cs files (D-70).</summary>
    public static readonly IReadOnlyList<string> SkippedFolders = ["bin", "obj", "node_modules", ".git"];

    /// <summary>Add to Diagram's target (D-73): the active diagram, else the only open one, else a choice among the open ones.</summary>
    public static Target ChooseTarget(string? active, IReadOnlyList<string> open) =>
        active is not null ? new Target(active, [])
        : open.Count == 1 ? new Target(open[0], [])
        : new Target(null, open.ToList());

    /// <summary>The suggested name of a new .csd: <c>Orders.cs</c> → <c>Orders.csd</c>, folder <c>Orders</c> → <c>Orders.csd</c>.</summary>
    public static string SuggestedName(string name, bool isFolder)
    {
        var stem = isFolder ? name : Regex.Replace(name, @"\.cs\z", "", RegexOptions.IgnoreCase);
        return (stem.Length > 0 ? stem : "Diagram") + ".csd";
    }

    /// <summary>Keeps the first <paramref name="limit"/> files; <c>Truncated</c> says whether some were left out.</summary>
    public static (IReadOnlyList<T> Files, bool Truncated) LimitFiles<T>(IReadOnlyList<T> files, int limit = MaxSourceFiles) =>
        (files.Take(limit).ToList(), files.Count > limit);

    /// <summary>Engine diagnostics as messages: warnings (problems in the sources, errors too) and notes ("nothing to add").</summary>
    public static (IReadOnlyList<string> Warnings, IReadOnlyList<string> Infos) MessagesOf(IReadOnlyList<Diagnostic> diagnostics) =>
        (diagnostics.Where(d => d.Severity != DiagnosticSeverity.Info).Select(d => d.Message).ToList(),
         diagnostics.Where(d => d.Severity == DiagnosticSeverity.Info).Select(d => d.Message).ToList());

    /// <summary>
    /// T-0112: where the sources declare the named types (class, interface, struct, record, enum or delegate), in the order of the
    /// names, then of the sources. A text search, so a declaration inside a comment counts too; the engine adds only real ones.
    /// </summary>
    public static IReadOnlyList<Declaration> DeclarationsOf(IReadOnlyList<string> names, IReadOnlyList<SourceFile> sources)
    {
        var found = new List<Declaration>();
        foreach (var name in names)
        {
            if (!Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*\z"))
            {
                continue;
            }

            var pattern = new Regex($@"\b(?:(?:class|interface|struct|enum|record)\s+(?:class\s+|struct\s+)?{name}\b|delegate\s+[^;(){{}}\n]*?\b{name}\s*[<(])");
            found.AddRange(sources.Where(s => pattern.IsMatch(s.Text)).Select(s => new Declaration(name, s.Path)));
        }

        return found;
    }

    /// <summary>T-0117: the question before overwriting files (D-201).</summary>
    public static string OverwriteQuestion(int existing, int total) =>
        $"{(existing == 1 ? "1 file already exists" : $"{existing} files already exist")} (of {total} to generate). Overwrite {(existing == 1 ? "it" : "them")}?";

    /// <summary>T-0117: a relative <c>/</c>-separated path that stays inside the folder it is joined to (no <c>..</c>, no root, no drive).</summary>
    public static bool SafePath(string path) =>
        path.Length > 0 && !path.Contains('\\') && !Regex.IsMatch(path, "^[A-Za-z]:") && path.Split('/').All(p => p.Length > 0 && p != "." && p != "..");

    /// <summary>
    /// The project file whose folder holds <paramref name="path"/>, the innermost one if projects are nested; <c>null</c> if none (B-0002).
    /// Solution folders and other hierarchies without a project file (<c>*proj</c>) don't count.
    /// </summary>
    public static string? OwningProject(IEnumerable<string> projectFiles, string path) => projectFiles
        .Where(p => p.EndsWith("proj", StringComparison.OrdinalIgnoreCase) && p.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(p))
        .Select(p => (File: p, Folder: Path.GetDirectoryName(p)!.TrimEnd('\\') + "\\"))
        .Where(p => path.StartsWith(p.Folder, StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(p => p.Folder.Length)
        .Select(p => p.File)
        .FirstOrDefault();

    /// <summary>
    /// The .cs files of the items, sorted by path: a .cs file itself, every .cs below a folder (skipping <see cref="SkippedFolders"/>),
    /// at most <paramref name="limit"/> + 1, so the caller can tell that there were more.
    /// </summary>
    public static IReadOnlyList<string> FindSources(IEnumerable<string> items, int limit = MaxSourceFiles)
    {
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            if (Directory.Exists(item))
            {
                Walk(item, found, limit + 1);
            }
            else if (CommandRules.IsCs(item) && File.Exists(item))
            {
                found.Add(Path.GetFullPath(item));
            }
        }

        return found.Take(limit + 1).ToList();
    }

    /// <summary>The path the engine sees: relative to the root with <c>/</c>, or the full path outside it.</summary>
    public static string RelativePath(string? root, string path)
    {
        var full = Path.GetFullPath(path);
        if (root is not null)
        {
            var prefix = Path.GetFullPath(root).TrimEnd('\\') + "\\";
            if (full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return full.Substring(prefix.Length).Replace('\\', '/');
            }
        }

        return full.Replace('\\', '/');
    }

    private static void Walk(string folder, SortedSet<string> found, int limit)
    {
        var pending = new Stack<string>();
        pending.Push(folder);
        while (pending.Count > 0 && found.Count < limit)
        {
            var current = pending.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current, "*.cs"))
                {
                    // "*.cs" can also match longer extensions through 8.3 short names: check again.
                    if (CommandRules.IsCs(file))
                    {
                        found.Add(Path.GetFullPath(file));
                    }
                }

                foreach (var sub in Directory.EnumerateDirectories(current))
                {
                    // Junctions and links are not followed: they can loop, or repeat a tree that is searched anyway.
                    if (!SkippedFolders.Contains(Path.GetFileName(sub), StringComparer.OrdinalIgnoreCase)
                        && (File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0)
                    {
                        pending.Push(sub);
                    }
                }
            }
            catch (Exception error) when (error is UnauthorizedAccessException or IOException)
            {
                // A folder that cannot be read is skipped.
            }
        }
    }
}
