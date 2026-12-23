using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Csd.Core.Contracts;
using Csd.Core.Export.Internal;

namespace Csd.Core.Export;

/// <summary>
/// Renders a <see cref="DiagramModel"/> as a standalone SVG file (app-decisions <em>Export</em>). The drawing mirrors the canvas
/// (<c>packages/canvas/src/render.ts</c>): same element order, class names, markers and text positions, in the light theme's
/// colours and without the interactive parts (D-79).
/// </summary>
public static class SvgExporter
{
    /// <summary>Margin around the diagram's bounds, as on the canvas.</summary>
    private const double Margin = 20;

    /// <summary>Size of a note's folded corner, as on the canvas.</summary>
    private const double Fold = 8;

    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    /// <summary>The canvas's CSS with its light-theme fallback colours fixed (D-79); lines are a fixed dark grey, as a file has no theme to mix them from (B-0003).</summary>
    private const string Css = """

        .csd-diagram text { fill: #222222; white-space: pre; }
        .csd-box-shape { fill: #ffffff; stroke: #444444; stroke-width: 1; }
        .csd-separator { stroke: #444444; stroke-width: 1; }
        .csd-name { font-weight: bold; }
        .csd-diagram .csd-stereotype { fill: #666666; }
        .csd-filled text { fill: #222222; }
        .csd-diagram .csd-filled .csd-stereotype { fill: #555555; }
        .csd-italic { font-style: italic; }
        .csd-underline { text-decoration: underline; }
        .csd-line { fill: none; stroke: #444444; stroke-width: 1; }
        .csd-dashed { stroke-dasharray: 6 4; }
        .csd-marker-carrier { stroke: none; }
        .csd-marker-hollow { fill: #ffffff; stroke: #444444; stroke-width: 1; }
        .csd-marker-filled { fill: #444444; stroke: #444444; stroke-width: 1; }
        .csd-marker-open { fill: none; stroke: #444444; stroke-width: 1; }
        .csd-template { fill: #ffffff; stroke: #444444; stroke-dasharray: 4 3; }
        .csd-qualifier { fill: #ffffff; stroke: #444444; }
        .csd-label { font-size: 0.95em; }
        .csd-note-shape { fill: #fff8c4; stroke: #a89a3c; }
        .csd-note-connector { fill: none; stroke: #a89a3c; stroke-dasharray: 3 3; }

        """;

    /// <summary>Marker ids per edge kind: at the source (marker-start) and at the target (marker-end).</summary>
    private static readonly Dictionary<EdgeKind, (string? Start, string? End)> Markers = new()
    {
        [EdgeKind.Generalization] = (null, "csd-triangle"),
        [EdgeKind.Realization] = (null, "csd-triangle"),
        [EdgeKind.Dependency] = (null, "csd-arrow"),
        [EdgeKind.Association] = (null, "csd-arrow"),
        [EdgeKind.Aggregation] = ("csd-diamond", null),
        [EdgeKind.Composition] = ("csd-diamond-filled", null),
        [EdgeKind.Nesting] = ("csd-nesting", null),
    };

    /// <summary>The SVG text of the model: an XML declaration and one <c>svg</c> element, lines ending in <c>\n</c>.</summary>
    /// <param name="model">The rendered diagram.</param>
    /// <param name="metrics">The metrics the model was rendered with; the font family and size go into the file (D-80).</param>
    public static string Export(DiagramModel model, TextMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(metrics);

        var b = model.Bounds;
        var minX = Math.Min(0, b.X - Margin);
        var minY = Math.Min(0, b.Y - Margin);
        var width = Math.Max(model.Canvas?.Width ?? 0, b.X + b.Width) + Margin - minX;
        var height = Math.Max(model.Canvas?.Height ?? 0, b.Y + b.Height) + Margin - minY;

        var parts = SharedLines.VisibleParts([.. model.Edges.Select(e => (e.Points, Dashed(e)))]);
        var root = El("svg",
            Attr("class", "csd-diagram"),
            Attr("viewBox", $"{Num(minX)} {Num(minY)} {Num(width)} {Num(height)}"),
            Attr("width", Num(width)),
            Attr("height", Num(height)),
            Attr("font-family", metrics.FontFamily),
            Attr("font-size", Num(metrics.FontSize)),
            model.Title is null ? null : El("title", model.Title),
            El("defs", MarkerDefs(), El("style", new XCData(Css))),
            El("rect", Attr("x", Num(minX)), Attr("y", Num(minY)), Attr("width", Num(width)), Attr("height", Num(height)), Attr("class", "csd-background"), Attr("fill", "#ffffff")),
            El("g", Attr("class", "csd-content"),
                El("g", Attr("class", "csd-edges"), model.Edges.Select((e, i) => RenderEdge(e, parts[i]))),
                El("g", Attr("class", "csd-boxes"), model.Boxes.Select(box => RenderBox(box, metrics))),
                El("g", Attr("class", "csd-notes"), model.Notes.Select(note => RenderNote(note, metrics)))));

        return Serialize(root);
    }

    private static IEnumerable<XElement> MarkerDefs()
    {
        static XElement Marker(string id, string viewBox, int refX, int refY, int w, int h, XElement shape) =>
            El("marker", Attr("id", id), Attr("viewBox", viewBox), Attr("refX", refX), Attr("refY", refY), Attr("markerWidth", w), Attr("markerHeight", h),
                Attr("markerUnits", "userSpaceOnUse"), Attr("orient", "auto-start-reverse"), shape);

        yield return Marker("csd-triangle", "0 0 12 12", 12, 6, 12, 12, El("path", Attr("d", "M0,0 L12,6 L0,12 z"), Attr("class", "csd-marker-hollow")));
        yield return Marker("csd-arrow", "0 0 10 10", 10, 5, 10, 10, El("path", Attr("d", "M0,0 L10,5 L0,10"), Attr("class", "csd-marker-open")));
        yield return Marker("csd-diamond", "0 0 16 10", 16, 5, 16, 10, El("path", Attr("d", "M0,5 L8,0 L16,5 L8,10 z"), Attr("class", "csd-marker-hollow")));
        yield return Marker("csd-diamond-filled", "0 0 16 10", 16, 5, 16, 10, El("path", Attr("d", "M0,5 L8,0 L16,5 L8,10 z"), Attr("class", "csd-marker-filled")));
        yield return Marker("csd-nesting", "0 0 12 12", 12, 6, 12, 12, El("g",
            El("circle", Attr("cx", 6), Attr("cy", 6), Attr("r", "5.5"), Attr("class", "csd-marker-hollow")),
            El("path", Attr("d", "M0.5,6 H11.5 M6,0.5 V11.5"), Attr("class", "csd-marker-open"))));
    }

    // --- Boxes -----------------------------------------------------------------------------------

    private static XElement RenderBox(Box box, TextMetrics metrics)
    {
        var (x, y, width, height) = (box.Bounds.X, box.Bounds.Y, box.Bounds.Width, box.Bounds.Height);
        var header = !box.Collapsed && box.Compartments.Count > 0 ? box.Compartments[0].Top : height;
        var lines = new List<(string Text, string Class)>();
        if (box.Header.Stereotype is { } stereotype)
        {
            lines.Add(($"«{stereotype}»", "csd-stereotype"));
        }

        lines.Add((box.Header.Name, Classes("csd-name", box.Header.Italic ? "csd-italic" : null, box.Header.Underline ? "csd-underline" : null)));
        var firstTop = y + ((header - (lines.Count * metrics.LineHeight)) / 2);

        var group = El("g", Attr("class", Classes("csd-box", $"csd-kind-{Name(box.Kind)}", box.Fill is null ? null : "csd-filled")));
        if (box.Doc is not null)
        {
            group.Add(El("title", box.Doc));
        }

        group.Add(El("rect", Attr("x", Num(x)), Attr("y", Num(y)), Attr("width", Num(width)), Attr("height", Num(height)), Attr("class", "csd-box-shape"),
            box.Fill is null ? null : Attr("style", $"fill:{box.Fill}")));
        for (var i = 0; i < lines.Count; i++)
        {
            group.Add(El("text", Attr("x", Num(x + (width / 2))), Attr("y", Num(Baseline(firstTop + (i * metrics.LineHeight), metrics))), Attr("text-anchor", "middle"),
                Attr("class", lines[i].Class), lines[i].Text));
        }

        if (!box.Collapsed)
        {
            foreach (var compartment in box.Compartments)
            {
                group.Add(El("line", Attr("x1", Num(x)), Attr("y1", Num(y + compartment.Top)), Attr("x2", Num(x + width)), Attr("y2", Num(y + compartment.Top)),
                    Attr("class", "csd-separator")));
                foreach (var line in compartment.Lines)
                {
                    group.Add(El("text", Attr("x", Num(x + metrics.Padding)), Attr("y", Num(y + line.Baseline)),
                        Attr("class", Classes("csd-member", line.Italic ? "csd-italic" : null, line.Underline ? "csd-underline" : null)),
                        line.Text, line.Doc is null ? null : El("title", line.Doc)));
                }
            }
        }

        if (box.Template is { } template)
        {
            var t = template.Bounds;
            group.Add(El("rect", Attr("x", Num(t.X)), Attr("y", Num(t.Y)), Attr("width", Num(t.Width)), Attr("height", Num(t.Height)), Attr("class", "csd-template")));
            for (var i = 0; i < template.Lines.Count; i++)
            {
                group.Add(El("text", Attr("x", Num(t.X + metrics.Padding)), Attr("y", Num(Baseline(t.Y + (metrics.Padding / 4) + (i * metrics.LineHeight), metrics))),
                    Attr("class", "csd-template-text"), template.Lines[i]));
            }
        }

        return group;
    }

    /// <summary>Baseline of a text line whose line box starts at <paramref name="top"/>, as on the canvas.</summary>
    private static double Baseline(double top, TextMetrics metrics) => top + ((metrics.LineHeight + metrics.FontSize) / 2) - (metrics.FontSize * 0.15);

    // --- Edges -----------------------------------------------------------------------------------

    private static bool Dashed(Edge edge) => edge.Kind is EdgeKind.Realization or EdgeKind.Dependency;

    /// <summary>The first segment from the far edge of the qualifier box on; null when the box covers all of it.</summary>
    private static List<Point>? PastQualifier(IReadOnlyList<Point> points, Rect box)
    {
        if (SharedLines.EndSegment(points, atEnd: false) is not [var from, var to])
        {
            return null;
        }

        // The line may go straight on after the end of a written path (diagram-contract 4.2: routed).
        foreach (var p in points.SkipWhile(p => p != to).Skip(1))
        {
            var on = (p.X == from.X && Math.Sign(p.Y - to.Y) == Math.Sign(to.Y - from.Y)) || (p.Y == from.Y && Math.Sign(p.X - to.X) == Math.Sign(to.X - from.X));
            if (!on)
            {
                break;
            }

            to = p;
        }

        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        return Math.Abs(dx) > box.Width || Math.Abs(dy) > box.Height
            ? [new Point(from.X + (Math.Sign(dx) * box.Width), from.Y + (Math.Sign(dy) * box.Height)), to]
            : null;
    }

    private static XElement RenderEdge(Edge edge, List<List<Point>> parts)
    {
        var (marker, end) = Markers[edge.Kind];
        var lineClass = Dashed(edge) ? "csd-line csd-dashed" : "csd-line";
        var group = El("g", Attr("class", $"csd-edge csd-edge-{Name(edge.Kind)}"));
        var points = edge.Points;
        // A diamond stands beyond the qualifier box, not under it (diagram-contract 4.2).
        var beyond = marker is null || edge.Qualifier is null ? null : PastQualifier(points, edge.Qualifier.Bounds);
        var start = beyond is null ? marker : null;
        if (SharedLines.IsWhole(points, parts))
        {
            group.Add(El("path", Attr("d", PathData(points)), Attr("class", lineClass),
                start is null ? null : Attr("marker-start", $"url(#{start})"),
                end is null ? null : Attr("marker-end", $"url(#{end})")));
        }
        else
        {
            // T-0105: only the parts no earlier line draws; the end markers sit on stroke-less copies of the end segments.
            if (parts.Count > 0)
            {
                group.Add(El("path", Attr("d", string.Join(' ', parts.Select(PathData))), Attr("class", lineClass)));
            }

            if (start is not null && SharedLines.EndSegment(points, atEnd: false) is { } first)
            {
                group.Add(El("path", Attr("d", PathData(first)), Attr("class", "csd-line csd-marker-carrier"), Attr("marker-start", $"url(#{start})")));
            }

            if (end is not null && SharedLines.EndSegment(points, atEnd: true) is { } last)
            {
                group.Add(El("path", Attr("d", PathData(last)), Attr("class", "csd-line csd-marker-carrier"), Attr("marker-end", $"url(#{end})")));
            }
        }

        if (edge.Qualifier is { } qualifier)
        {
            var q = qualifier.Bounds;
            group.Add(
                El("rect", Attr("x", Num(q.X)), Attr("y", Num(q.Y)), Attr("width", Num(q.Width)), Attr("height", Num(q.Height)), Attr("class", "csd-qualifier")));
            for (var i = 0; i < qualifier.Lines.Count; i++)
            {
                var y = q.Y + (q.Height * (i + 0.5) / qualifier.Lines.Count) + 4;
                group.Add(El("text", Attr("x", Num(q.X + (q.Width / 2))), Attr("y", Num(y)), Attr("text-anchor", "middle"), Attr("class", "csd-label"), qualifier.Lines[i]));
            }

            if (beyond is not null)
            {
                group.Add(El("path", Attr("d", PathData(beyond)), Attr("class", "csd-line csd-marker-carrier"), Attr("marker-start", $"url(#{marker})")));
            }
        }

        foreach (var label in edge.Labels)
        {
            group.Add(El("text", Attr("x", Num(label.Position.X)), Attr("y", Num(label.Position.Y)), Attr("text-anchor", Name(label.Anchor)),
                Attr("class", label.Underline ? "csd-label csd-underline" : "csd-label"), label.Text));
        }

        return group;
    }

    // --- Notes -----------------------------------------------------------------------------------

    private static XElement RenderNote(Note note, TextMetrics metrics)
    {
        var (x, y, width, height) = (note.Bounds.X, note.Bounds.Y, note.Bounds.Width, note.Bounds.Height);
        var shape = $"M{Num(x)},{Num(y)} H{Num(x + width - Fold)} L{Num(x + width)},{Num(y + Fold)} V{Num(y + height)} H{Num(x)} Z M{Num(x + width - Fold)},{Num(y)} V{Num(y + Fold)} H{Num(x + width)}";
        var group = El("g", Attr("class", "csd-note"));
        if (note.Connector is { Count: > 1 } connector)
        {
            group.Add(El("path", Attr("d", PathData(connector)), Attr("class", "csd-note-connector")));
        }

        group.Add(El("path", Attr("d", shape), Attr("class", "csd-note-shape")));
        var lines = note.Text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            group.Add(El("text", Attr("x", Num(x + metrics.Padding)), Attr("y", Num(Baseline(y + (metrics.Padding / 2) + (i * metrics.LineHeight), metrics))),
                Attr("class", "csd-note-text"), lines[i]));
        }

        return group;
    }

    // --- Helpers ---------------------------------------------------------------------------------

    private static XElement El(string name, params object?[] content) => new(Svg + name, content);

    private static XAttribute Attr(string name, object value) => new(name, value);

    private static string Classes(params string?[] classes) => string.Join(' ', classes.Where(c => c is not null));

    /// <summary>The contract's JSON name of an enum value (camelCase), as the canvas uses it in class names.</summary>
    private static string Name<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    /// <summary>"M x,y L x,y …", as on the canvas.</summary>
    private static string PathData(IReadOnlyList<Point> points) =>
        string.Join(' ', points.Select((p, i) => $"{(i == 0 ? 'M' : 'L')}{Num(p.X)},{Num(p.Y)}"));

    /// <summary>Rounds to 3 decimals as the canvas does (JavaScript <c>Math.round</c>: halves up).</summary>
    private static string Num(double value)
    {
        var rounded = Math.Floor((value * 1000) + 0.5) / 1000;
        return (rounded == 0 ? 0 : rounded).ToString("R", CultureInfo.InvariantCulture);
    }

    private static string Serialize(XElement root)
    {
        var text = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = true, IndentChars = "  ", NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace };
        using (var writer = XmlWriter.Create(text, settings))
        {
            root.Save(writer);
        }

        return text.Append('\n').ToString();
    }
}
