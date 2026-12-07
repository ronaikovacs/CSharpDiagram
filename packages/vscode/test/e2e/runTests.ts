// Integration test runner (T-0047): downloads VS Code into .vscode-test, installs the .NET Install Tool (our extension
// dependency), copies the fixture into a fresh workspace and runs dist-test/suite.js in the extension host.
import { execFileSync } from "node:child_process";
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { downloadAndUnzipVSCode, resolveCliArgsFromVSCodeExecutablePath, runTests } from "@vscode/test-electron";

async function main(): Promise<void> {
  const extension = resolve(__dirname, "..");
  const fixture = resolve(extension, "../../tests/fixtures/AbstractFactory.csd");
  const workspace = mkdtempSync(join(tmpdir(), "csd-e2e-"));
  copyFileSync(fixture, join(workspace, "AbstractFactory.csd"));
  mkdirSync(join(workspace, "code"));
  copyFileSync(resolve(extension, "../../examples/AbstractFactory/AbstractFactory.cs"), join(workspace, "code", "AbstractFactory.cs"));
  writeFileSync(join(workspace, "Broken.csd"), readFileSync(fixture, "utf8").replace("public interface IGuiFactory", "public interface IGuiFactory ("));

  const vscodeExecutablePath = await downloadAndUnzipVSCode(process.env.CSD_E2E_VSCODE ?? "stable");
  const [cli, ...args] = resolveCliArgsFromVSCodeExecutablePath(vscodeExecutablePath);
  execFileSync(cli!, [...args, "--install-extension", "ms-dotnettools.vscode-dotnet-runtime"], { stdio: "inherit", shell: process.platform === "win32" });

  await runTests({
    vscodeExecutablePath,
    extensionDevelopmentPath: extension,
    extensionTestsPath: join(extension, "dist-test", "suite.js"),
    launchArgs: [workspace, "--disable-workspace-trust", "--skip-welcome", "--skip-release-notes"],
  });
}

main().catch((error: unknown) => {
  console.error(error);
  process.exit(1);
});
