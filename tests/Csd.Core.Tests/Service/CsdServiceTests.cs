using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using Csd.Core.Service;
using Csd.Core.Tests.Editing;

namespace Csd.Core.Tests.Service;

public class CsdServiceTests
{
    private static readonly string Fixture = File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd"));

    [Fact]
    public void InitializeReportsVersions()
    {
        var result = CsdService.Initialize(new InitializeParams(ProtocolVersion.Current, "test"), "1.2.3");

        Assert.Equal((ProtocolVersion.Current, "1.2.3"), (result.ProtocolVersion, result.EngineVersion));
        Assert.Equal(FormatVersion.Supported, result.FormatVersions);
    }

    [Theory]
    [InlineData("0.2")]
    [InlineData("1.0")]
    [InlineData("")]
    public void InitializeRejectsOtherProtocols(string version)
    {
        Assert.Equal(ErrorCodes.UnsupportedProtocol, Assert.Throws<ServiceException>(() => CsdService.Initialize(new InitializeParams(version, "test"), "1")).Code);
    }

    [Fact]
    public void RenderEqualsThePipelineAndEchoesTheVersion()
    {
        var result = CsdService.Render(new RenderParams("file:///a.csd", 7, Fixture, TextMetrics.Default));
        var direct = DiagramBuilder.Build(CsdParser.Parse(Fixture), TextMetrics.Default);

        Assert.Equal(7, result.DocumentVersion);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(JsonSerializer.Serialize(direct.Model, ContractJson.Options), JsonSerializer.Serialize(result.Model, ContractJson.Options));
    }

    [Fact]
    public void UnreadableTextHasNoModelButDiagnostics()
    {
        var result = CsdService.Render(new RenderParams("file:///a.csd", 1, "using Csd; namespace S; )))", TextMetrics.Default));

        Assert.Null(result.Model);
        Assert.Contains(result.Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void EditReturnsTextEditsAndEchoesTheVersion()
    {
        var result = CsdService.Edit(new EditParams("file:///a.csd", 3, Fixture, TextMetrics.Default, new MoveBoxEdit("Examples.AbstractFactory.IGuiFactory", 1, 2), EditTestKit.Settings));

        Assert.Equal(3, result.DocumentVersion);
        Assert.Contains("[Position(1, 2)]", EditTestKit.ApplyEdits(Fixture, result.Edits), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("using Csd;\nnamespace S;\nclass T { }", ErrorCodes.InvalidEdit)]
    [InlineData("using Csd; namespace S; )))", ErrorCodes.UnreadableText)]
    public void EditErrorsBecomeServiceExceptions(string text, int code)
    {
        var parameters = new EditParams("file:///a.csd", 1, text, TextMetrics.Default, new MoveBoxEdit("S.Nope", 1, 2), EditTestKit.Settings);

        Assert.Equal(code, Assert.Throws<ServiceException>(() => CsdService.Edit(parameters)).Code);
    }

    [Fact]
    public void CancellationSurfacesAsOperationCanceled()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => CsdService.Render(new RenderParams("file:///a.csd", 1, Fixture, TextMetrics.Default), cancelled.Token));
        Assert.ThrowsAny<OperationCanceledException>(() => CsdService.Edit(new EditParams("file:///a.csd", 1, Fixture, TextMetrics.Default, new MoveBoxEdit("Examples.AbstractFactory.IGuiFactory", 1, 2), EditTestKit.Settings), cancelled.Token));
    }

    [Fact]
    public void ExportDrawsTextWithErrorsAndRejectsNothingToDraw()
    {
        var drawable = CsdService.Export(new ExportParams("file:///a.csd", "using Csd;\nnamespace S;\nclass T { int }\n", TextMetrics.Default, ExportFormat.Svg));

        Assert.Contains(">T</text>", drawable.Content, StringComparison.Ordinal);
        var error = Assert.Throws<ServiceException>(() => CsdService.Export(new ExportParams("file:///a.csd", "using Csd; namespace S; )))", TextMetrics.Default, ExportFormat.Svg)));
        Assert.Equal(ErrorCodes.UnreadableText, error.Code);
    }

    [Fact]
    public void WarmUpRuns()
    {
        CsdService.WarmUp();
    }
}
