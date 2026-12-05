# ADR 0005: Canvas in TypeScript with plain SVG

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The canvas runs in a VS Code webview and later in Visual Studio's WebView2, so it must be JavaScript or WebAssembly. The engine already computes all geometry.

## Options

1. **TypeScript + plain SVG**, own rendering and gesture code.
2. **TypeScript + a diagram library** (JointJS, maxGraph, React Flow, Sprotty).
3. **Blazor WebAssembly.**
4. **Native WPF in Visual Studio** plus a web canvas in VS Code.

## Decision

Option 1. Libraries bring their own model and routing, which would duplicate the engine. Blazor loads the .NET runtime into the webview in both editors (in-process Visual Studio extensions run on .NET Framework 4.8, so no native `BlazorWebView`). Native WPF means a second canvas. Recorded in [app-decisions.md](../app-decisions.md) (*Canvas*).

## Consequences

- Small, fast-starting canvas, debuggable with webview developer tools.
- Selection, zoom/pan, hit testing and drag handles are written by us; scope is bounded because the canvas does no layout.
- The canvas follows the editor theme; the host sends theme colours (contract change pending, see [diagram-contract.md](../diagram-contract.md) 7.1).
