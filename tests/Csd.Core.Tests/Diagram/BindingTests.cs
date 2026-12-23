using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Diagram.Internal;
using Csd.Core.Export;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>Binding labels on the lines to generic base types (csd-syntax 5.1, T-0163).</summary>
public class BindingTests
{
    private static readonly LabelPlacer Labels = new(new TextMeasurer(TextMetrics.Default));

    private static DiagramModel Build(string body) => DiagramBuilder.Build(CsdParser.Parse("using Csd;\nnamespace S;\n" + body), TextMetrics.Default).Model;

    private static bool Overlap(Rect a, Rect b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    [Theory]
    [InlineData("class A : Repo<Order> {} class Repo<T> {}", "«bind» T → Order")]
    [InlineData("class A : IRepo<List<Order>?> {} interface IRepo<T> {}", "«bind» T → List<Order>?")]
    [InlineData("interface A : IRepo<int> {} interface IRepo<T> {}", "«bind» T → int")]
    [InlineData("class A : Map<string, Order> {} class Map<TKey, TValue> {}", "«bind» TKey → string, TValue → Order")]
    [InlineData("class A<TKey> : Map<TKey, Order> {} class Map<TKey, TValue> {}", "«bind» TValue → Order")]
    [InlineData("class A<T> : Map<T, T> {} class Map<TKey, TValue> {}", "«bind» TKey → T, TValue → T")]
    [InlineData("class A<T> : Repo<T> {} class Repo<T> {}", null)]
    [InlineData("class A : Repo {} class Repo {}", null)]
    [InlineData("class A : B {} class B : Exception {}", null)]
    public void Texts(string body, string? expected)
    {
        var label = Assert.Single(Build(body).Edges).Labels.SingleOrDefault();

        Assert.Equal(expected, label?.Text);
        Assert.True(label is null or { Role: LabelRole.Binding, Moved: false, Underline: false });
    }

    [Fact]
    public void OtherLinesHaveNone()
    {
        var model = Build("class A { Repo<int> a; [ShowDependencies] void M(Repo<string> r); class N<T> {} } class Repo<T> {}");

        Assert.DoesNotContain(model.Edges.SelectMany(e => e.Labels), l => l.Role == LabelRole.Binding);
    }

    /// <summary>Many subclasses of few generic types, in rows, with notes and associations between them.</summary>
    private static string Dense(int count) => string.Join('\n', Enumerable.Range(0, count).Select(i =>
            $"[Position({40 + (i % 5 * 170)}, {260 + (i / 5 * 110)})] class Repository{i} : Repo<Order{i}>{(i % 2 == 0 ? $", IFind<int, Order{i}>" : "")} {{ {(i > 0 ? $"public Repository{i - 1} Next;" : "")} }}"))
        + "\n[Position(150, 40)] class Repo<T> { public void Add(T item); }\n[Position(560, 40), Note(\"finds things\", 0, 90)] interface IFind<TKey, TValue> { TValue Find(TKey key); }";

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(20)]
    public void LabelsCoverNoBoxNoteOrText(int count)
    {
        var model = Build(Dense(count));
        var bindings = model.Edges.SelectMany(e => e.Labels.Where(l => l.Role == LabelRole.Binding)).Select(Labels.Bounds).ToList();
        var others = model.Edges.SelectMany(e => e.Labels.Where(l => l.Role != LabelRole.Binding)).Select(Labels.Bounds).ToList();

        Assert.Equal(count + ((count + 1) / 2), bindings.Count);
        Assert.All(bindings, b => Assert.DoesNotContain(model.Boxes, x => Overlap(b, x.Bounds)));
        Assert.All(bindings, b => Assert.DoesNotContain(model.Notes, x => Overlap(b, x.Bounds)));
        Assert.All(bindings, b => Assert.DoesNotContain(others, x => Overlap(b, x)));
        Assert.All(bindings, b => Assert.Single(bindings, x => Overlap(b, x)));
        Assert.All(bindings, b => Assert.True(b.X >= model.Bounds.X - 0.001 && b.Y >= model.Bounds.Y - 0.001 && b.X + b.Width <= model.Bounds.X + model.Bounds.Width + 0.001 && b.Y + b.Height <= model.Bounds.Y + model.Bounds.Height + 0.001));
    }

    [Theory]
    [InlineData("class A : Repo<Order> {}", "class Repo<T> {}")]
    [InlineData("class A : Repo<Order> { int a; int b; int c; int d; int e; }", "class Repo<T> { int a; int b; int c; int d; int e; }")]
    public void BetweenBoxesSideBySideTheyStandAboveOrBelow(string derived, string generic)
    {
        var model = Build($"[Position(40, 200)] {derived} [Position(130, 200)] {generic}");
        var label = Labels.Bounds(Assert.Single(Assert.Single(model.Edges).Labels));

        Assert.True(model.Boxes[1].Bounds.X - model.Boxes[0].Bounds.X - model.Boxes[0].Bounds.Width < label.Width);
        Assert.DoesNotContain(model.Boxes, b => Overlap(label, b.Bounds));
    }

    [Fact]
    public void TheExportsShowThem()
    {
        var model = Build("class A : Repo<List<Order>> {} class Repo<T> {}");

        Assert.Contains("«bind» T → List&lt;Order&gt;</text>", SvgExporter.Export(model, TextMetrics.Default), StringComparison.Ordinal);
        Assert.Contains(" <|-- A : «bind» T → List#lt;Order#gt;\n", MermaidExporter.Export(model), StringComparison.Ordinal);
    }
}
