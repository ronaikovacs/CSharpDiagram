# Phase 20 — Visual Studio: commands and public release

> Code: `src/Csd.VisualStudio`, `.github/workflows`, docs and wiki · Status: **planned** 2026-12-20 (outline; detailed after phase 19)

## Goal

Bring the Visual Studio extension on par with VS Code and publish both under one version (planned: 1.1.0).

## Entry criteria

- Phase 19 signed off.

## Scope

1. **Solution Explorer:** *Create .csd*, *Add to Diagram* and *Update from Code* on `.cs` files, folders and projects; *Generate C# Skeleton…* on `.csd` files.
2. **Diagram and code view:** *Export as SVG*, *Export as Mermaid*, *Arrange All*, *Add Referenced Type*, *Reveal in Diagram*, *Restart Engine*.
3. **Marketplace page:** description, icon, screenshots from Visual Studio, licence, third-party notices, privacy note.
4. **Wiki:** installation and the places where Visual Studio differs.
5. **Release workflow** for both extensions from one tag ([ADR 0013](../adr/0013-one-version-for-both-extensions.md)), without a stored token.

## To settle when the phase starts

| Topic | What is known |
|---|---|
| Publishing without a token | Documented for Visual Studio extensions: `VsixPublisher.exe publish … -oidc`. The copy in Visual Studio 18.9 does not have the option yet, so CI needs a newer one (candidate: the `Microsoft.VSSDK.BuildTools` package). |
| First upload | Not documented whether the first version can be published this way. If not, the user uploads it by hand once. |
| Publisher policy | The existing policy names this repository and `release.yml`. Whether it also covers the new extension is to be checked; the user changes it if needed. |
| New files in projects | SDK-style projects include files by folder; older projects need the file added. |
| Marketplace name | Proposed: the same display name, internal name `csd-visualstudio`. The user decides. |

## Exit criteria

- Every VS Code command has its Visual Studio counterpart, or a documented reason why not.
- The user has checked the release VSIX.
- With the user's go-ahead: both extensions published under the same version, and the Visual Studio one installed from the Marketplace.
