---
id: T-0123
type: review
phase: 18-public-release
module: vscode
status: review
priority: high
depends-on: []
---

# T-0123: Privacy and security check

## Description

Check that the extension and engine make no network requests (except the .NET Install Tool getting the runtime), collect nothing, and run nothing from the workspace. Reviewer agent.

## Acceptance criteria

- [x] Findings recorded; README privacy section matches them.

## Notes

Reviewer agent, read-only, 2026-12-15:

- Network: none in the extension, webview, canvas or engine. The .NET runtime comes from the .NET Install Tool (`dotnet.findPath`, then `dotnet.acquire`, `runtime.ts`).
- Telemetry: none; logs go to the local *CSD* output channel.
- Workspace code: only parsed (`CSharpSyntaxTree.ParseText`); never compiled, emitted, loaded or run. The only process is the bundled engine.
- Webview: CSP `default-src 'none'`, nonce scripts, no `connect-src`; `localResourceRoots` is `dist`; messages are a closed set without file paths.
- File writes: only where the user picks (save dialogs, skeleton folder with `safePath`).
- Untrusted workspaces: supported fully (T-0058). Kept: nothing from the workspace runs (D-204, night decision); the README says so.
