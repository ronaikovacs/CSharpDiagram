using System.Reflection;
using NetArchTest.Rules;

namespace Csd.ArchitectureTests;

/// <summary>
/// Enforces the module dependency rules from docs/architecture.md.
/// </summary>
public class ModuleDependencyTests
{
    private const string Root = "Csd.Core";

    private static readonly string[] Modules =
        ["Contracts", "Model", "Diagram", "Editing", "Conversion", "Export", "Service"];

    /// <summary>Allowed module dependencies (besides the module itself). Must match docs/architecture.md.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["Contracts"] = [],
        ["Model"] = ["Contracts"],
        ["Diagram"] = ["Contracts", "Model"],
        ["Editing"] = ["Contracts", "Model", "Diagram"],
        ["Conversion"] = ["Contracts", "Model"],
        ["Export"] = ["Contracts"],
        ["Service"] = ["Contracts", "Model", "Diagram", "Editing", "Conversion", "Export"],
    };

    private static readonly Assembly CoreAssembly = Core.CsdCore.Assembly;

    public static TheoryData<string> ModuleNames()
    {
        var data = new TheoryData<string>();
        foreach (var module in Modules)
        {
            data.Add(module);
        }

        return data;
    }

    [Fact]
    public void EveryModuleHasARule()
    {
        Assert.Equal(Modules.Order(), Allowed.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void ModuleDependsOnlyOnAllowedModules(string module)
    {
        var forbidden = Modules
            .Where(other => other != module && !Allowed[module].Contains(other))
            .Select(other => $"{Root}.{other}")
            .ToArray();

        var result = Types.InAssembly(CoreAssembly)
            .That().ResideInNamespace($"{Root}.{module}")
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void NoModuleUsesAnotherModulesInternals(string module)
    {
        var internals = Modules
            .Where(other => other != module)
            .Select(other => $"{Root}.{other}.Internal")
            .ToArray();

        var result = Types.InAssembly(CoreAssembly)
            .That().ResideInNamespace($"{Root}.{module}")
            .ShouldNot().HaveDependencyOnAny(internals)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void CoreHasNoTransportOrUiDependencies()
    {
        var result = Types.InAssembly(CoreAssembly)
            .ShouldNot().HaveDependencyOnAny("StreamJsonRpc", "Csd.Engine")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    /// <summary>Roslyn is used only by Model, Editing and Conversion (docs/architecture.md).</summary>
    [Theory]
    [InlineData("Contracts")]
    [InlineData("Diagram")]
    [InlineData("Export")]
    [InlineData("Service")]
    public void OnlyTextModulesUseRoslyn(string module)
    {
        var result = Types.InAssembly(CoreAssembly)
            .That().ResideInNamespace($"{Root}.{module}")
            .ShouldNot().HaveDependencyOn("Microsoft.CodeAnalysis")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    /// <summary>MSAGL is used only inside <c>Diagram.Internal</c>, and no public type exposes it (ADR 0010).</summary>
    [Fact]
    public void OnlyDiagramInternalUsesMsagl()
    {
        var result = Types.InAssembly(CoreAssembly)
            .That().DoNotResideInNamespace($"{Root}.Diagram.Internal")
            .ShouldNot().HaveDependencyOn("Microsoft.Msagl")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void EngineUsesOnlyServiceAndContracts()
    {
        var forbidden = Modules
            .Where(module => module is not ("Service" or "Contracts"))
            .Select(module => $"{Root}.{module}")
            .ToArray();

        var result = Types.InAssembly(Assembly.Load("Csd.Engine"))
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void ContractGeneratorUsesOnlyContracts()
    {
        var forbidden = Modules
            .Where(module => module != "Contracts")
            .Select(module => $"{Root}.{module}")
            .ToArray();

        var result = Types.InAssembly(Assembly.Load("Csd.ContractGen"))
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static string Describe(TestResult result) =>
        result.IsSuccessful
            ? "OK"
            : "Violating types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
