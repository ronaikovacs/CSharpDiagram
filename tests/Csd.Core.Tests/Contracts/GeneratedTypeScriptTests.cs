using Csd.ContractGen;

namespace Csd.Core.Tests.Contracts;

/// <summary>Fails when packages/contract/src/generated.ts no longer matches the C# contract (ADR 0007).</summary>
public class GeneratedTypeScriptTests
{
    [Fact]
    public void CommittedFileMatchesTheContract()
    {
        var path = Path.Combine(Fixtures.RepositoryRoot, "packages", "contract", "src", "generated.ts");
        var committed = File.Exists(path) ? File.ReadAllText(path).ReplaceLineEndings("\n") : "";
        var expected = TypeScriptGenerator.Generate(TypeScriptGenerator.ContractTypes());

        Assert.True(
            committed == expected,
            $"{path} is out of date with Csd.Core.Contracts. Run '{TypeScriptGenerator.Command}' and commit the result.");
    }
}
