# Phase 06 — Module: Engine host

> Code: `Csd.Core.Service` + `src/Csd.Engine` · Status: **done** · Signed off by the user on 2026-12-07 (M2 reached: engine renders and edits fixtures over JSON-RPC). (all tasks done 2026-12-07, PR #19.)

## Goal

Expose the engine as a JSON-RPC process implementing `initialize`, `diagram/render`, `diagram/edit` and `shutdown`/`exit` of diagram-contract 6, through a facade over the modules.

## Entry criteria

- Phase 01 signed off; dependencies done: Contracts, Model, Diagram, Editing.
- Relevant spikes and their ADR updates are done (see [01-planning.md](01-planning.md)).

## Outline

**Boundaries**

- **In:** `Csd.Core.Service` facade (ADR 0009) with `Render` and `Edit`; `Csd.Engine` console app with StreamJsonRpc over stdio, LSP-style framing; `initialize`, `diagram/render`, `diagram/edit`, `shutdown` / `exit`; cancellation; error codes (9.2); logging to stderr; protocol version check.
- **Out:** document state (the engine is stateless, ADR 0004). The conversion requests and `diagram/export`: phases 09 and 10 each add their Service method and JSON-RPC method on top of this phase.

**Depends on:** Service uses Contracts, Model, Diagram, Editing (Conversion and Export are added in phases 09 and 10); `Csd.Engine` → Service, Contracts only.

**Owned data:** None (stateless).

**Key interfaces (names, detailed at phase start):** `CsdService` (facade), `EngineServer` (JSON-RPC target in `Csd.Engine`).

**Rough scope:** Small–medium. Transport as in spike T-0006: `HeaderDelimitedMessageHandler` + `SystemTextJsonFormatter` with the contract options; `[JsonRpcMethod("diagram/…", UseSingleObjectParameterDeserialization = true)]`; stderr logging; publish with `UseAppHost=false`, `InvariantGlobalization`. Optional Roslyn warm-up after `initialize` (cold parse about 0.3 s).

**Acceptance criteria (high level)**

- An integration test starts `Csd.Engine`, sends `initialize`, `diagram/render` and `diagram/edit` for the fixtures and gets the expected results.
- Cancelled and invalid requests return the error codes of diagram-contract 9.2.
- Architecture tests confirm `Csd.Engine` uses only Service and Contracts.

## Contract

Written 2026-12-06 at the start of the phase (overnight run; decisions D-43..D-45 below and in the night report).

### `Csd.Core.Service` (Facade, ADR 0009)

```csharp
public static class CsdService
{
    // diagram-contract 6.2. Throws ServiceException(UnsupportedProtocol) unless params.ProtocolVersion == ProtocolVersion.Current.
    public static InitializeResult Initialize(InitializeParams parameters, string engineVersion);

    // Parse + render. Model is null when the text has no types and has syntax errors (same rule as Editing's unreadableText).
    // Diagnostics: Model's, then Diagram's. OperationCanceledException when cancelled.
    public static RenderResult Render(RenderParams parameters, CancellationToken cancellationToken = default);

    // EditApplier; an EditError becomes ServiceException(error.Code). OperationCanceledException when cancelled.
    public static EditResult Edit(EditParams parameters, CancellationToken cancellationToken = default);

    // Parses a small text once so Roslyn is loaded and JIT-compiled (spike T-0006: cold parse ~0.3 s).
    public static void WarmUp();
}

public sealed class ServiceException(int code, string message) : Exception(message)
{
    public int Code { get; }   // ErrorCodes (diagram-contract 9.2)
}
```

### `Csd.Engine` (console app; uses only Service and Contracts)

- `EngineServer`: the JSON-RPC target. `initialize`, `diagram/render`, `diagram/edit` (`[JsonRpcMethod(..., UseSingleObjectParameterDeserialization = true)]`), `shutdown` (request) and `exit` (notification). A `ServiceException` becomes a `LocalRpcException` with its code; cancellation gives -32800 (StreamJsonRpc).
- `Program`: `HeaderDelimitedMessageHandler` over stdout/stdin with `SystemTextJsonFormatter` using `ContractJson.Options`; logging with Microsoft.Extensions.Logging console provider, everything to stderr (architecture.md). Exit code 0 after `shutdown` + `exit`, 1 for `exit` without `shutdown` or when the stream ends (LSP).
- Publish: framework-dependent, `UseAppHost=false`, `InvariantGlobalization=true` (ADR 0003, spike T-0006).

### Decisions

| Id | Decision | Area |
|---|---|---|
| D-43 | Requests before `initialize` are served (the engine is stateless; nothing depends on it). Requests after `shutdown` fail with -32600 (invalid request), as in LSP. | Engine |
| D-44 | `initialize` accepts only the exact protocol version `ProtocolVersion.Current`; anything else is `unsupportedProtocol` (-32010 since P-02). | Service |
| D-45 | After `initialize` the engine warms Roslyn in the background (`CsdService.WarmUp`); a render that arrives first just waits for the same load. | Engine |

### Errors

| Situation | Result |
|---|---|
| Protocol mismatch | -32010 `unsupportedProtocol` |
| `diagram/edit` on unreadable text | -32011 `unreadableText` |
| Unknown id / edit does not apply | -32012 `invalidEdit` |
| `$/cancelRequest` | -32800 `requestCancelled` |
| Malformed params | -32602 (StreamJsonRpc) |

## Tasks

| Task | Title | Depends on |
|---|---|---|
| [T-0030](../tasks/T-0030-service-facade.md) | `CsdService` facade and `ServiceException` | — |
| [T-0031](../tasks/T-0031-engine-jsonrpc-server.md) | `Csd.Engine` JSON-RPC server, logging, publish settings | T-0030 |
| [T-0032](../tasks/T-0032-engine-integration-tests.md) | Integration tests: process, initialize/render/edit, errors, cancellation | T-0031 |

## Agents and handoffs

| Step | Role | Input | Output (handoff artifact) |
|---|---|---|---|
| 1 | Architect / designer | This outline, specs, ADRs | *Contract* section added to this doc: public types and their responsibilities; tasks `T-NNNN` created in `docs/tasks/` |
| 2 | Implementer | One task file | Code + unit tests on a short-lived branch; task status `review` |
| 3 | Tester | Task acceptance criteria | Additional tests (golden tests on fixtures where relevant); test notes in the task file |
| 4 | Reviewer | Diff, task, architecture rules | Review notes; task `done` or back to step 2 |

Parallelism only for tasks that touch separate files. **Final say:** the user. Stop and ask when the spec is ambiguous, when a change needs a new module dependency (ADR), or when the contract (diagram-contract.md) has to change.

## Exit criteria

- All tasks of this phase `done`; acceptance criteria above met.
- `dotnet build`, `dotnet test` pass; architecture tests pass.
- Specs updated where the implementation clarified them.
- User sign-off.
