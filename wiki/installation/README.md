[← CSD wiki](../README.md)

# Installation

You need **VS Code 1.100 or later** on Windows, macOS or Linux. Everything else is set up for you.

## 1. Download the extension

Open the [Releases page](https://github.com/ronaikovacs/CSharpDiagram/releases) and download `csd-vscode-<version>.vsix` from the newest release.

## 2. Install it

Pick one:

- **In VS Code:** open the Extensions view (`Ctrl+Shift+X`), click **⋯** at the top, choose **Install from VSIX…** and select the file.
- **From a terminal:**

  ```powershell
  code --install-extension csd-vscode-0.3.0.vsix
  ```

VS Code also installs Microsoft's **.NET Install Tool** extension, which CSD needs.

## 3. Open a diagram

Open any `.csd` file, for example `examples/UmlDiagrams/UmlDiagrams.csd` from this repository.

The first time, CSD may download the **.NET 10 runtime** (it shows a progress message; it takes about 10 seconds). If .NET 10 or later is already installed, it is used and nothing is downloaded.

When the boxes appear, you are done. Next: [Getting Started](../getting-started/README.md).

## Updating

Install the newer `.vsix` the same way. It replaces the old version. Reload VS Code when it asks.

## Uninstalling

Extensions view → **C# Diagram (CSD)** → **Uninstall**. Your `.csd` files are ordinary text files and stay as they are.

## If it doesn't work

| What you see | What to do |
|---|---|
| The `.csd` opens as text, not as a diagram | Right-click the editor tab → **Reopen Editor With…** → **CSD Diagram**. |
| A message that .NET could not be installed | Check your internet connection, then click **Retry** in the message. Or install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) yourself. |
| The diagram stays grey or empty | Run **CSD: Restart Engine** from the Command Palette (`Ctrl+Shift+P`). |

More in [Troubleshooting and FAQ](../troubleshooting/README.md).
