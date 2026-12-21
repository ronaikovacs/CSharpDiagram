# Csd.VisualStudio

The Visual Studio 2026 extension (ADR 0011): `.csd` files open as a diagram, with *View Code* on the same text buffer.

## Build and test

```powershell
npm install
npm run build
dotnet build Csd.VisualStudio.slnx
dotnet test Csd.VisualStudio.slnx
```

`npm run build` makes the canvas bundle the VSIX takes from `packages/vscode/dist`. The VSIX is `bin/<Configuration>/net48/Csd.VisualStudio.vsix`.

## Check in Visual Studio

Visual Studio is not on the CI runners, so the editor is checked locally in the **experimental instance** (your normal Visual Studio is not touched):

```powershell
dotnet build Csd.VisualStudio.slnx -c Release
powershell -ExecutionPolicy Bypass -File src/Csd.VisualStudio/check-in-vs.ps1
```

It installs the VSIX into the experimental instance and opens a copy of `examples/AbstractFactory/AbstractFactory.csd`. It waits until the canvas shows its first model, saves a screenshot to `%TEMP%\csd-vs-check`, and closes only that Visual Studio. It then checks that the engine ended. The *CSD* Output pane is also written to `%TEMP%\csd-vs-check\csd.log` (environment variable `CSD_LOG_FILE`).

Uninstall from the experimental instance:

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\VSIXInstaller.exe" /rootSuffix:Exp /uninstall:ronaikovacs.csd-visualstudio
```
