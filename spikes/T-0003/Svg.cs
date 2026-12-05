using System.Globalization;
using System.Text;

namespace T0003;

public static class Svg
{
    static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    public static void Write(string path, Diagram d, Dictionary<string, List<P>> routes, string caption)
    {
        var maxX = d.Boxes.Max(b => b.Right) + 60;
        var maxY = d.Boxes.Max(b => b.Bottom) + 60;
        foreach (var p in routes.Values.SelectMany(x => x)) { maxX = Math.Max(maxX, p.X + 40); maxY = Math.Max(maxY, p.Y + 40); }
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {F(maxX)} {F(maxY + 30)}\" width=\"{F(maxX)}\" height=\"{F(maxY + 30)}\" font-family=\"Consolas, monospace\" font-size=\"11\">\n");
        sb.Append("<defs><marker id=\"tri\" viewBox=\"0 0 12 12\" refX=\"12\" refY=\"6\" markerWidth=\"12\" markerHeight=\"12\" markerUnits=\"userSpaceOnUse\" orient=\"auto\"><path d=\"M0,0 L12,6 L0,12 z\" fill=\"#fff\" stroke=\"#333\"/></marker>");
        sb.Append("<marker id=\"open\" viewBox=\"0 0 10 10\" refX=\"10\" refY=\"5\" markerWidth=\"10\" markerHeight=\"10\" markerUnits=\"userSpaceOnUse\" orient=\"auto\"><path d=\"M0,0 L10,5 L0,10\" fill=\"none\" stroke=\"#333\"/></marker>");
        sb.Append("<marker id=\"dia\" viewBox=\"0 0 16 10\" refX=\"0\" refY=\"5\" markerWidth=\"16\" markerHeight=\"10\" markerUnits=\"userSpaceOnUse\" orient=\"auto\"><path d=\"M0,5 L8,0 L16,5 L8,10 z\" fill=\"#fff\" stroke=\"#333\"/></marker></defs>\n");
        sb.Append($"<rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><text x=\"10\" y=\"{F(maxY + 20)}\" fill=\"#555\">{System.Security.SecurityElement.Escape(caption)}</text>\n");
        foreach (var b in d.Boxes)
            sb.Append($"<rect x=\"{F(b.X)}\" y=\"{F(b.Y)}\" width=\"{F(b.W)}\" height=\"{F(b.H)}\" fill=\"#f4f7fb\" stroke=\"#333\"/><text x=\"{F(b.X + b.W / 2)}\" y=\"{F(b.Y + 16)}\" text-anchor=\"middle\" font-weight=\"bold\">{System.Security.SecurityElement.Escape(b.Id)}</text>\n");
        foreach (var e in d.Edges)
        {
            if (!routes.TryGetValue(e.Id, out var pts) || pts.Count < 2) continue;
            var (dash, start, end) = e.Kind switch
            {
                EdgeKind.Generalization => ("", "", "tri"),
                EdgeKind.Realization => ("6 4", "", "tri"),
                EdgeKind.Dependency => ("6 4", "", "open"),
                EdgeKind.Aggregation or EdgeKind.Composition => ("", "dia", ""),
                _ => ("", "", ""),
            };
            sb.Append($"<polyline points=\"{string.Join(" ", pts.Select(p => F(p.X) + "," + F(p.Y)))}\" fill=\"none\" stroke=\"#333\"");
            if (dash != "") sb.Append($" stroke-dasharray=\"{dash}\"");
            if (start != "") sb.Append($" marker-start=\"url(#{start})\"");
            if (end != "") sb.Append($" marker-end=\"url(#{end})\"");
            sb.Append("/>\n");
        }
        sb.Append("</svg>\n");
        File.WriteAllText(path, sb.ToString());
    }
}
