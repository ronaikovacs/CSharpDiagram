using System.Text.RegularExpressions;

namespace T0003;

public static class Samples
{
    /// <summary>examples/AbstractFactory: boxes and notes with the sizes of the hand-drawn SVG; edges as in the .csd.</summary>
    public static Diagram AbstractFactory() => new("abstract-factory",
    [
        new("Application", 40, 40, 260, 160), new("ApplicationConfigurator", 40, 300, 287, 66), new("AppConfig", 40, 520, 120, 38),
        new("IGuiFactory", 520, 40, 214, 78), new("WinFactory", 420, 240, 214, 66), new("MacFactory", 660, 240, 214, 66),
        new("IButton", 1000, 40, 120, 62), new("WinButton", 900, 200, 120, 50), new("MacButton", 1100, 200, 120, 50),
        new("ICheckbox", 1000, 380, 120, 62), new("WinCheckbox", 900, 540, 120, 50), new("MacCheckbox", 1100, 540, 120, 50),
        new("note:IGuiFactory", 750, 40, 122, 24), new("note:Application", 40, 220, 260, 24), new("note:file", 900, 640, 333, 40),
    ],
    [
        new("WinFactory->IGuiFactory", EdgeKind.Realization, "WinFactory", "IGuiFactory", From: new(Side.Top), Draw: [30]),
        new("MacFactory->IGuiFactory", EdgeKind.Realization, "MacFactory", "IGuiFactory", From: new(Side.Top), Draw: [30]),
        new("WinButton->IButton", EdgeKind.Realization, "WinButton", "IButton"),
        new("MacButton->IButton", EdgeKind.Realization, "MacButton", "IButton"),
        new("WinCheckbox->ICheckbox", EdgeKind.Realization, "WinCheckbox", "ICheckbox", From: new(Side.Top), To: new(Side.Bottom, 0.3)),
        new("MacCheckbox->ICheckbox", EdgeKind.Realization, "MacCheckbox", "ICheckbox", From: new(Side.Top), To: new(Side.Bottom, 0.7)),
        new("IGuiFactory->IButton", EdgeKind.Dependency, "IGuiFactory", "IButton"),
        new("IGuiFactory->ICheckbox", EdgeKind.Dependency, "IGuiFactory", "ICheckbox"),
        new("ApplicationConfigurator->Application", EdgeKind.Dependency, "ApplicationConfigurator", "Application", From: new(Side.Right), Draw: [30, -140]),
        new("ApplicationConfigurator->AppConfig", EdgeKind.Dependency, "ApplicationConfigurator", "AppConfig"),
        new("Application::_factory", EdgeKind.Association, "Application", "IGuiFactory"),
        new("Application::_button", EdgeKind.Aggregation, "Application", "IButton", From: new(Side.Top), Draw: [20, 760]),
    ]);

    /// <summary>The routes of the hand-drawn examples/AbstractFactory/AbstractFactory.svg, as a reference.</summary>
    public static Dictionary<string, List<P>> HandDrawn(string svgPath)
    {
        var r = new Dictionary<string, List<P>>();
        var titleToId = new (string Title, string Id)[]
        {
            ("WinFactory ⇢", "WinFactory->IGuiFactory"), ("MacFactory ⇢", "MacFactory->IGuiFactory"), ("WinButton ⇢", "WinButton->IButton"),
            ("MacButton ⇢", "MacButton->IButton"), ("WinCheckbox ⇢", "WinCheckbox->ICheckbox"), ("MacCheckbox ⇢", "MacCheckbox->ICheckbox"),
            ("IGuiFactory → IButton", "IGuiFactory->IButton"), ("IGuiFactory → ICheckbox", "IGuiFactory->ICheckbox"),
            ("ApplicationConfigurator → Application ", "ApplicationConfigurator->Application"), ("ApplicationConfigurator → AppConfig", "ApplicationConfigurator->AppConfig"),
            ("_factory", "Application::_factory"), ("_button", "Application::_button"),
        };
        foreach (Match m in Regex.Matches(File.ReadAllText(svgPath), "<path class=\"edge[^\"]*\" d=\"([^\"]+)\"[^>]*><title>([^<]+)</title>"))
        {
            var id = titleToId.FirstOrDefault(t => m.Groups[2].Value.Replace("&lt;", "<").Replace("&gt;", ">").StartsWith(t.Title, StringComparison.Ordinal) || m.Groups[2].Value.StartsWith(t.Title, StringComparison.Ordinal)).Id;
            if (id is null) continue;
            var pts = new List<P>(); P cur = default;
            foreach (Match c in Regex.Matches(m.Groups[1].Value, "([MHV])([\\d.,]+)"))
            {
                var v = c.Groups[2].Value;
                cur = c.Groups[1].Value switch
                {
                    "M" => new P(double.Parse(v.Split(',')[0]), double.Parse(v.Split(',')[1])),
                    "H" => cur with { X = double.Parse(v) },
                    _ => cur with { Y = double.Parse(v) },
                };
                pts.Add(cur);
            }
            r[id] = pts;
        }
        return r;
    }

    /// <summary>A synthetic diagram of n boxes: hierarchies, associations and dependencies, boxes on a jittered grid (as a user would place them).</summary>
    public static Diagram Synthetic(int n, int seed = 42)
    {
        var rnd = new Random(seed);
        var cols = (int)Math.Ceiling(Math.Sqrt(n));
        var boxes = new List<Box>();
        for (var i = 0; i < n; i++)
        {
            var (c, r) = (i % cols, i / cols);
            var w = 120 + rnd.Next(0, 5) * 20; var h = 40 + rnd.Next(0, 6) * 16;
            boxes.Add(new($"T{i:00}", 40 + c * 280 + rnd.Next(0, 60), 40 + r * 220 + rnd.Next(0, 50), w, h));
        }
        var edges = new List<EdgeSpec>();
        // Hierarchies: about one third of the types are bases; derived types are nearby (row below).
        for (var i = cols; i < n; i++)
        {
            if (rnd.NextDouble() < 0.6)
            {
                var baseIdx = Math.Clamp(i - cols + rnd.Next(-1, 2), 0, n - 1);
                if (baseIdx != i) edges.Add(new($"g{i}", rnd.NextDouble() < 0.5 ? EdgeKind.Generalization : EdgeKind.Realization, $"T{i:00}", $"T{baseIdx:00}"));
            }
        }
        // Associations / aggregations / compositions and dependencies, anywhere.
        for (var k = 0; k < n * 0.8; k++)
        {
            var a = rnd.Next(n); var b = rnd.Next(n);
            if (a == b) continue;
            var kind = (EdgeKind)rnd.Next(2, 6);
            edges.Add(new($"a{k}", kind, $"T{a:00}", $"T{b:00}"));
        }
        // A few fixed anchors and Draw paths, as users would set them.
        for (var k = 0; k < edges.Count; k += 7)
            edges[k] = edges[k] with { From = new Anchor((Side)rnd.Next(4), 0.5), Draw = rnd.NextDouble() < 0.5 ? [30, rnd.Next(-80, 80)] : null };
        return new($"synthetic-{n}", boxes, edges);
    }
}
