[← CSD wiki](../README.md)

# CSD in Visual Studio

CSD also runs in **Visual Studio 2026**, from version 1.1.0. The diagram, the `.csd` format and the engine are the same as in VS Code, so a team can mix both editors. This page covers installing it and what is different.

## Install

You need **Visual Studio 2026** (version 18.0 or later) on Windows, x64 or Arm64, and the **.NET 10 runtime** or later.

- **In Visual Studio:** **Extensions → Manage Extensions**, search for **C# Diagram (CSD)**, click **Install**, then close Visual Studio so the installer can finish.
- **From the Marketplace page:** [C# Diagram (CSD) for Visual Studio](https://marketplace.visualstudio.com/items?itemName=ronaikovacs.csd-visualstudio).
- **From a file:** download `csd-visualstudio-<version>.vsix` from the [Releases page](https://github.com/ronaikovacs/CSharpDiagram/releases) and double-click it.

The VS Code extension is [C# Diagram (CSD) for VS Code](https://marketplace.visualstudio.com/items?itemName=ronaikovacs.csd-vscode). Both carry the same version number.

### .NET 10

The diagram needs the .NET 10 runtime (or later). CSD looks in this order:

1. the folder in the `DOTNET_ROOT` environment variable;
2. the default install folder (`C:\Program Files\dotnet`);
3. the copy of .NET that comes with Visual Studio.

If none is found, the diagram shows a yellow bar: **Download .NET 10** opens Microsoft's download page; after installing, click **Retry**. Unlike VS Code, CSD in Visual Studio never downloads anything itself.

## Where things are

| In VS Code | In Visual Studio |
|---|---|
| Explorer right-click: **Create .csd**, **Add to Diagram** | Solution Explorer right-click on C# files, folders **or projects** |
| Explorer right-click on a `.csd`: **Generate C# Skeleton…** | the same, in Solution Explorer |
| Editor title menu of a diagram | right-click the diagram's **tab**: Update from Code, Generate C# Skeleton…, Export, Arrange All, Open as Code |
| **Reveal in Diagram** in the editor title | right-click in a `.csd` open as code |
| Command Palette | **Extensions → CSD**, and Feature Search (`Ctrl+Q`, type "CSD") |
| Problems panel | **Error List** |
| Settings → CSD | **Tools → Options → CSD** |
| Output → CSD | **View → Output**, choose **CSD** |

Inside the diagram everything is the same: the palette, the right-click menus, the keyboard ([Mouse and Keyboard](../shortcuts/README.md)).

## What is different

- **Projects.** A project in Solution Explorer stands for its folder. *Create .csd* on a project suggests the project's folder for the new file. An SDK-style project picks the file up by itself; an older project gets it added if the file is inside that project's folder, wherever the `.csd` is. The same goes for the files of *Generate C# Skeleton…*.
- **Where sources come from.** *Update from Code* and *Add Referenced Type…* read the C# files in the solution's folder, or in the diagram's own folder if it is outside the solution (VS Code: the workspace folder). Unsaved changes in open files count.
- **Messages** are message boxes, not notifications. Progress shows in the status bar.
- **Choosing.** Where VS Code shows a quick pick (which diagram, which types, Mermaid file or clipboard), Visual Studio shows a small list.
- **Code view.** Open a `.csd` as code with **Open as Code** (or **View Code** on the file in Solution Explorer). It is coloured as C# by Visual Studio's own C# compiler (Roslyn), so CSD's attributes and the types the diagram mentions are coloured like real code. This needs Visual Studio 18.13 or later; older versions show the code uncoloured.
- **Errors** are underlined in the code view and listed in the Error List while the diagram is open. Double-click an entry to go to the line.
- **Themes.** The diagram follows Visual Studio's light, dark and high contrast themes, and Windows' contrast themes.
- **Undo.** `Ctrl+Z` and `Ctrl+Y` in the diagram undo and redo the text's own history, as in VS Code; `Ctrl+S` saves.

## If it doesn't work

| What you see | What to do |
|---|---|
| The `.csd` opens as text | Right-click the file → **Open With…** → **CSD Diagram**, and click **Set as Default**. |
| A yellow bar about .NET 10 | Install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0), then click **Retry**. |
| The diagram stops updating | **Extensions → CSD → Restart Engine**. |
| The Solution Explorer commands are missing | Open a solution or a `.csd` first: CSD loads when a solution opens. |
| The code view is not coloured | Update Visual Studio to 18.13 or later. |
| Anything else | **View → Output**, choose **CSD**, and include that log when you [report the problem](https://github.com/ronaikovacs/CSharpDiagram/issues). |

More in [Troubleshooting and FAQ](../troubleshooting/README.md).
