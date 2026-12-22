# CSD — C# Diagram

UML class diagrams written as C#. A `.csd` file holds C# type declarations plus layout attributes; the extensions for VS Code and Visual Studio 2026 open it as a drag-and-drop diagram.

**[Wiki](https://github.com/ronaikovacs/CSharpDiagram/wiki)**: install the extension, make a first diagram, learn the format. Developer docs: [docs/README.md](docs/README.md).

## Build

```
dotnet build Csd.slnx
dotnet test Csd.slnx
npm install
npm run build
npm test
```

Requires the .NET 10 SDK and Node.js ≥ 22.

## Licence

[MIT](LICENSE).
