using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>The caches are shared by the whole process, so these tests run alone (other tests would evict entries).</summary>
[CollectionDefinition(nameof(CacheTests), DisableParallelization = true)]
public sealed class CacheCollection;

/// <summary>T-0104, D-190: an edit and the render after it parse and build each text once.</summary>
[Collection(nameof(CacheTests))]
public sealed class CacheTests
{
    private const string Text = "using Csd;\nnamespace S;\npublic class A { public B Other { get; } }\npublic class B : A { }\n";

    [Fact]
    public void The_same_text_gives_the_same_model()
    {
        Assert.Same(CsdParser.Parse(Text), CsdParser.Parse(Text));
    }

    [Fact]
    public void Another_text_gives_another_model()
    {
        Assert.NotSame(CsdParser.Parse(Text), CsdParser.Parse(Text + "public class C { }\n"));
    }

    [Fact]
    public void The_same_model_and_metrics_give_the_same_diagram()
    {
        var model = CsdParser.Parse(Text);
        Assert.Same(DiagramBuilder.Build(model, TextMetrics.Default), DiagramBuilder.Build(model, TextMetrics.Default with { }));
    }

    [Fact]
    public void Other_metrics_give_another_diagram()
    {
        var model = CsdParser.Parse(Text);
        var wide = DiagramBuilder.Build(model, TextMetrics.Default with { CharWidth = 9 });
        Assert.NotSame(DiagramBuilder.Build(model, TextMetrics.Default), wide);
        Assert.True(wide.Model.Boxes[0].Bounds.Width > DiagramBuilder.Build(model, TextMetrics.Default).Model.Boxes[0].Bounds.Width);
    }

    [Fact]
    public void A_cancelled_build_is_not_cached()
    {
        var model = CsdParser.Parse(Text + "public class D { }\n");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => DiagramBuilder.Build(model, TextMetrics.Default, cancelled.Token));
        Assert.NotEmpty(DiagramBuilder.Build(model, TextMetrics.Default).Model.Boxes);
    }

    [Fact]
    public void A_cached_diagram_equals_a_new_build()
    {
        var text = Text + "public class E { public A First { get; } }\n";
        var cached = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default);
        for (var i = 0; i < 10; i++)
        {
            CsdParser.Parse(text + new string(' ', i + 1));   // pushes the text out of the parse cache
        }

        var fresh = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(cached.Model), System.Text.Json.JsonSerializer.Serialize(fresh.Model));
    }
}
