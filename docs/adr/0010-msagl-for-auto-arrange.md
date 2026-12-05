# ADR 0010: MSAGL for the layered auto-arrange, own router and grid placement

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The Diagram module needs:

- an edge router (`IEdgeRouter`)
- placement of boxes without `Position`
- a layered layout for the *auto-arrange* command (base types above derived types; app-decisions *Auto-layout*)

Spike T-0003 compared our own implementations with Microsoft Automatic Graph Layout (MSAGL) on the AbstractFactory example and a synthetic 36-box diagram.

## Options

1. **Our own code for everything:** grid A* router, grid placement and a Sugiyama-style layered layout. No dependency, but our layered layout had 58 crossings against MSAGL's 33, 127 bends against 84, and no packing of separate groups. Reaching MSAGL's quality needs proper x-coordinate assignment, crossing reduction and component packing.
2. **Our own router and grid placement; MSAGL's Sugiyama layout for auto-arrange.** Each part uses the better result from the spike. Auto-arrange is an explicit command, so its 110 ms for 36 boxes is acceptable.
3. **MSAGL for routing and layout.** In the spike, its rectilinear router produced longer routes with more bends and was 3–6× slower. It would also put a dependency at the centre of a feature we want to tune (`Draw` completion, anchor rules).

## Decision

Option 2.

- `IEdgeRouter`: our own orthogonal visibility grid + A* router, as described in the T-0003 result.
- `IAutoLayout` for boxes without `Position`: our own grid placement.
- `IAutoLayout` for *auto-arrange*: MSAGL's `SugiyamaLayoutSettings` / `LayoutHelpers.CalculateLayout`, used for box positions only. Edges are then routed by our router.

**Package:**

- NuGet `AutomaticGraphLayout` (1.1.12): `netstandard2.0`, no dependencies, 1.6 MB.
- MIT licence. The licence was checked in the source repository, microsoft/automatic-graph-layout, which is still maintained. The nuspec itself carries no licence metadata.
- The version will be pinned in `Directory.Packages.props` when the auto-arrange command is built (after v1).

## Consequences

- **Timing:** auto-arrange itself is after v1 (vision.md). v1 builds the router and the grid placement; the MSAGL adapter, its package reference and its architecture test come with the auto-arrange command.

- **One external library in `Csd.Core`** besides Roslyn (once auto-arrange is built). It will only be used in `Csd.Core.Diagram.Internal`, behind the `IAutoLayout` adapter (Strategy, ADR 0009).
  - No MSAGL type appears in any public contract.
  - An architecture test will check that only `Diagram.Internal` references `Microsoft.Msagl`.
- **Adapter work:** MSAGL's y axis points up, and it places sources above targets. The adapter flips y and reverses hierarchy edges so base types end up on top, as in the spike.
- **Replaceable:** if the package goes stale or causes problems, it can be swapped for our own layered layout without touching other modules. The spike's Sugiyama-lite version is a starting point.
- **Determinism:** auto-arrange writes `Position` attributes, so its output is stored in the text. Render-time placement (grid) and routing stay our own code and stay deterministic.
