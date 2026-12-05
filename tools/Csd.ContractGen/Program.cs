using Csd.ContractGen;

// Writes the TypeScript contract types (ADR 0007). Run from the repository root: npm run generate:contract
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: Csd.ContractGen <output file>, e.g. packages/contract/src/generated.ts");
    return 2;
}

var output = Path.GetFullPath(args[0]);
var content = TypeScriptGenerator.Generate(TypeScriptGenerator.ContractTypes());
var unchanged = File.Exists(output) && await File.ReadAllTextAsync(output).ConfigureAwait(false) == content;
if (!unchanged)
{
    await File.WriteAllTextAsync(output, content).ConfigureAwait(false);
}

Console.WriteLine($"{output}: {(unchanged ? "up to date" : "written")}");
return 0;
