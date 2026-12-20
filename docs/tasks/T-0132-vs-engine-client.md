---
id: T-0132
type: task
phase: 19-visual-studio-editor
module: visualstudio
status: todo
priority: high
depends-on: [T-0131]
---

# T-0132: Engine client, .NET lookup and the CSD output pane

## Description

C# `EngineClient` (start on first use, `initialize`, restart limit as D-55, shutdown) and `RuntimeLocator` (ADR 0012: installed .NET 10, then Visual Studio's copy, else a message with *Download .NET 10* and *Retry*). Engine log and host events go to a *CSD* pane in the Output window.

## Acceptance criteria

- [ ] Unit tests run the real engine from .NET Framework: render, edit, error codes, restart limit, shutdown.
- [ ] `RuntimeLocator` is tested with fake folders for all three cases.
- [ ] The engine log appears in the *CSD* output pane.
- [ ] With no runtime found, the editor shows *Download .NET 10* (opens the download page) and *Retry*; tested with a fake locator.
- [ ] No download, no network use.
