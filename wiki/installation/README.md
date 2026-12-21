[← CSD wiki](../README.md)

# Installation

You need **VS Code 1.100 or later** on Windows, macOS or Linux. Everything else is set up for you.

Using Visual Studio 2026? See [CSD in Visual Studio](../visual-studio/README.md).

## 1. Install the extension

Pick one:

- **In VS Code:** open the Extensions view (`Ctrl+Shift+X`), search for **C# Diagram (CSD)** and click **Install**.
- **From a terminal:**

  ```powershell
  code --install-extension ronaikovacs.csd-vscode
  ```

- **From a file** (no Marketplace access): download `csd-vscode-<version>.vsix` from the [Releases page](https://github.com/ronaikovacs/CSharpDiagram/releases), then Extensions view → **⋯** → **Install from VSIX…**.

Did you install a version before 1.0.0 from a file? Uninstall it first: it counts as a different extension (`csd.csd-vscode`).

VS Code also installs Microsoft's **.NET Install Tool** extension, which CSD needs.

## 2. Open a diagram

Open any `.csd` file, for example `examples/UmlDiagrams/UmlDiagrams.csd` from this repository.

The first time, CSD may download the **.NET 10 runtime** (it shows a progress message; it takes about 10 seconds). If .NET 10 or later is already installed, it is used and nothing is downloaded.

When the boxes appear, you are done. Next: [Getting Started](../getting-started/README.md).

## Updating

VS Code updates extensions from the Marketplace by itself. If you installed from a file, install the newer `.vsix` the same way.

## Uninstalling

Extensions view → **C# Diagram (CSD)** → **Uninstall**. Your `.csd` files are ordinary text files and stay as they are.

## If it doesn't work

| What you see | What to do |
|---|---|
| The `.csd` opens as text, not as a diagram | Right-click the editor tab → **Reopen Editor With…** → **CSD Diagram**. |
| A message that .NET could not be installed | Check your internet connection, then click **Retry** in the message. Or install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) yourself. |
| The diagram stays grey or empty | Run **CSD: Restart Engine** from the Command Palette (`Ctrl+Shift+P`). |

More in [Troubleshooting and FAQ](../troubleshooting/README.md).
