using Csd.VisualStudio.Session;
using Csd.VisualStudio.Theme;

namespace Csd.VisualStudio.Tests;

/// <summary>The theme script and the undo / redo command path of the diagram view (T-0135).</summary>
public sealed class ThemeAndUndoTests
{
    [Fact]
    public void The_script_sets_and_clears_known_variables()
    {
        var script = ThemeCss.Script([new("--vscode-editor-background", 30, 30, 30, 255), new("--vscode-focusBorder", 0, 120, 212, 128), new("--vscode-contrastBorder", 0, 0, 0, 0)]);
        Assert.Equal(
            "(s=>{s.setProperty('--vscode-editor-background','rgba(30,30,30,1)');s.setProperty('--vscode-focusBorder','rgba(0,120,212,0.502)');s.removeProperty('--vscode-contrastBorder');})(document.documentElement.style);",
            script);
    }

    [Theory]
    [InlineData(true, 0x1f, 0xd4, "HighContrast")]
    [InlineData(false, 0x00, 0xff, "HighContrast")]
    [InlineData(false, 0xff, 0x00, "HighContrast")]
    [InlineData(false, 0x1f, 0xcc, "Dark")]
    [InlineData(false, 0xf5, 0x1e, "Light")]
    [InlineData(false, 0xfe, 0x40, "Light")]
    [InlineData(false, 0x00, 0xcc, "Dark")]
    [InlineData(false, 0x08, 0xf7, "HighContrast")]
    [InlineData(false, 0x09, 0xf7, "Dark")]
    [InlineData(false, 0xf6, 0x00, "Light")]
    public void The_theme_kind_follows_Windows_and_extreme_Visual_Studio_themes(bool windows, int background, int text, string expected)
    {
        var kind = ThemeCss.Kind(windows, ((byte)background, (byte)background, (byte)background), ((byte)text, (byte)text, (byte)text));
        Assert.Equal(expected, kind.ToString());
    }

    [Fact]
    public void Unknown_variables_are_refused()
    {
        Assert.Throws<ArgumentException>(() => ThemeCss.Script([new("x');alert(1);('", 0, 0, 0, 255)]));
    }

    [Fact]
    public void Every_variable_the_canvas_uses_is_mapped()
    {
        var used = Directory.EnumerateFiles(Path.Combine(PackagingTests.RepoRootPath, "packages"), "*.ts", SearchOption.AllDirectories)
            .Where(f => !f.Contains("node_modules") && !f.Contains(Path.DirectorySeparatorChar + "dist" + Path.DirectorySeparatorChar))
            .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"var\((--vscode-[A-Za-z-]+)").Cast<System.Text.RegularExpressions.Match>())
            .Select(m => m.Groups[1].Value)
            .Distinct();
        Assert.Empty(used.Except(ThemeCss.Variables));
    }

    [Fact]
    public void Undo_and_redo_go_to_the_history_when_possible()
    {
        var history = new FakeHistory { CanUndo = true };
        Assert.True(UndoCommands.Query(UndoCommands.UndoId, history));
        Assert.False(UndoCommands.Query(UndoCommands.RedoId, history));
        Assert.Null(UndoCommands.Query(1, history));

        Assert.True(UndoCommands.Execute(UndoCommands.UndoId, history));
        Assert.False(UndoCommands.Execute(UndoCommands.RedoId, history));
        Assert.False(UndoCommands.Execute(1, history));
        Assert.Equal(["undo"], history.Calls);

        history.CanRedo = true;
        Assert.True(UndoCommands.Execute(UndoCommands.RedoId, history));
        Assert.Equal(["undo", "redo"], history.Calls);
    }

    [Theory]
    [InlineData("{\"type\":\"csd.vs.key\",\"key\":\"undo\"}", UndoCommands.UndoId)]
    [InlineData("{\"type\":\"csd.vs.key\",\"key\":\"redo\"}", UndoCommands.RedoId)]
    [InlineData("{\"type\":\"csd.vs.key\",\"key\":\"save\"}", UndoCommands.SaveId)]
    public void Host_key_messages_become_commands(string json, uint id)
    {
        Assert.Equal(id, UndoCommands.KeyCommand(json));
    }

    [Theory]
    [InlineData("{\"type\":\"select\",\"ids\":[]}")]
    [InlineData("{\"type\":\"csd.vs.key\",\"key\":\"delete\"}")]
    [InlineData("{\"type\":\"csd.vs.key\",")]
    public void Other_messages_are_not_commands(string json)
    {
        Assert.Null(UndoCommands.KeyCommand(json));
    }

    private sealed class FakeHistory : IUndoTarget
    {
        public bool CanUndo { get; set; }

        public bool CanRedo { get; set; }

        public List<string> Calls { get; } = [];

        public void Undo() => Calls.Add("undo");

        public void Redo() => Calls.Add("redo");
    }
}
