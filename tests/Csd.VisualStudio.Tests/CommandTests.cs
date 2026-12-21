using System.Text.Json;
using System.Xml.Linq;
using Csd.VisualStudio.Commands;

namespace Csd.VisualStudio.Tests;

/// <summary>The command table and when each command is shown (T-0141).</summary>
public sealed class CommandTests
{
    private static readonly XNamespace Vsct = "http://schemas.microsoft.com/VisualStudio/2005-10-18/CommandTable";

    private static XDocument Table => XDocument.Load(Path.Combine(PackagingTests.RepoRootPath, "src", "Csd.VisualStudio", "CsdCommands.vsct"));

    [Fact]
    public void Every_VS_Code_command_has_a_Visual_Studio_command_with_the_same_title()
    {
        using var package = JsonDocument.Parse(File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "packages", "vscode", "package.json")));
        var titles = Table.Descendants(Vsct + "ButtonText").Select(t => t.Value).ToList();
        foreach (var command in package.RootElement.GetProperty("contributes").GetProperty("commands").EnumerateArray())
        {
            // Add Referenced Type is the canvas's own menu item (T-0112), not a command in either host's menus.
            if (command.GetProperty("command").GetString() == "csd.pullIn")
            {
                continue;
            }

            Assert.Contains(command.GetProperty("title").GetString(), titles);
        }
    }

    [Fact]
    public void The_table_ids_are_the_enum_values()
    {
        var ids = Table.Descendants(Vsct + "IDSymbol").ToDictionary(s => (string)s.Attribute("name")!, s => Convert.ToInt32((string)s.Attribute("value")!, 16));
        foreach (CsdCommand command in Enum.GetValues(typeof(CsdCommand)))
        {
            Assert.Equal((int)command, ids["cmd" + command]);
        }

        Assert.Equal(Enum.GetValues(typeof(CsdCommand)).Length, Table.Descendants(Vsct + "Button").Count());
    }

    [Fact]
    public void The_command_set_guid_is_the_one_in_the_code()
    {
        var guid = Table.Descendants(Vsct + "GuidSymbol").Single(g => (string)g.Attribute("name")! == "guidCsdCommands");
        var code = File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "src", "Csd.VisualStudio", "Commands", "CsdCommands.cs"));
        Assert.Contains(((string)guid.Attribute("value")!).Trim('{', '}'), code);
    }

    [Theory]
    [InlineData(CsdCommand.CreateCsd, "a.cs", NodeKind.File, true)]
    [InlineData(CsdCommand.CreateCsd, "src", NodeKind.Folder, true)]
    [InlineData(CsdCommand.CreateCsd, "a.csproj", NodeKind.Project, true)]
    [InlineData(CsdCommand.CreateCsd, "a.txt", NodeKind.File, false)]
    [InlineData(CsdCommand.AddToDiagram, "a.cs", NodeKind.File, true)]
    [InlineData(CsdCommand.AddToDiagram, "a.csd", NodeKind.File, false)]
    [InlineData(CsdCommand.GenerateSkeleton, "a.csd", NodeKind.File, true)]
    [InlineData(CsdCommand.GenerateSkeleton, "a.cs", NodeKind.File, false)]
    [InlineData(CsdCommand.GenerateSkeleton, "src", NodeKind.Folder, false)]
    [InlineData(CsdCommand.ExportSvg, "a.csd", NodeKind.File, false)]
    [InlineData(CsdCommand.RestartEngine, "a.txt", NodeKind.File, true)]
    public void Solution_Explorer_shows_the_commands_of_the_selection(CsdCommand command, string path, NodeKind kind, bool visible)
    {
        var context = new CommandContext([new SelectedNode(@"C:\p\" + path, kind)], SolutionExplorerActive: true, DiagramActive: false, CsdCodeActive: false);
        Assert.Equal(visible, CommandRules.Visible(command, context));
    }

    [Fact]
    public void A_mixed_selection_shows_Create_only_without_other_files()
    {
        CommandContext Of(params SelectedNode[] nodes) => new(nodes, true, false, false);
        Assert.True(CommandRules.Visible(CsdCommand.CreateCsd, Of(new(@"C:\a.cs", NodeKind.File), new(@"C:\src", NodeKind.Folder))));
        Assert.False(CommandRules.Visible(CsdCommand.CreateCsd, Of(new(@"C:\a.cs", NodeKind.File), new(@"C:\b.json", NodeKind.File))));
        Assert.False(CommandRules.Visible(CsdCommand.GenerateSkeleton, Of(new(@"C:\a.csd", NodeKind.File), new(@"C:\b.csd", NodeKind.File))));
        Assert.False(CommandRules.Visible(CsdCommand.CreateCsd, Of()));
        // The solution node, references and other nodes without a file.
        Assert.False(CommandRules.Visible(CsdCommand.CreateCsd, Of(new SelectedNode("", NodeKind.Other))));
        Assert.False(CommandRules.Visible(CsdCommand.AddToDiagram, Of(new(@"C:\a.cs", NodeKind.File), new("", NodeKind.Other))));
    }

    [Theory]
    [InlineData(CsdCommand.UpdateFromCode, true, true)]
    [InlineData(CsdCommand.GenerateSkeleton, true, true)]
    [InlineData(CsdCommand.ExportSvg, true, true)]
    [InlineData(CsdCommand.ExportMermaid, true, true)]
    [InlineData(CsdCommand.OpenAsCode, true, false)]
    [InlineData(CsdCommand.ArrangeAll, true, false)]
    [InlineData(CsdCommand.RevealInDiagram, false, true)]
    [InlineData(CsdCommand.CreateCsd, false, false)]
    [InlineData(CsdCommand.AddToDiagram, false, false)]
    public void Documents_show_the_commands_of_their_view(CsdCommand command, bool inDiagram, bool inCode)
    {
        Assert.Equal(inDiagram, CommandRules.Visible(command, new CommandContext([], false, DiagramActive: true, CsdCodeActive: false)));
        Assert.Equal(inCode, CommandRules.Visible(command, new CommandContext([], false, DiagramActive: false, CsdCodeActive: true)));
    }

    [Fact]
    public void Without_a_CSD_document_only_Restart_Engine_shows()
    {
        foreach (CsdCommand command in Enum.GetValues(typeof(CsdCommand)))
        {
            Assert.Equal(command == CsdCommand.RestartEngine, CommandRules.Visible(command, CommandContext.None));
        }
    }
}
