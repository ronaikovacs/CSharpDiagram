# ADR 0004: JSON-RPC over stdio, stateless engine

- **Status:** Accepted
- **Date:** 2026-12-05

## Context

The host (TypeScript) must call the engine (.NET). Documents change often; the engine may crash or be restarted.

## Options

1. **JSON-RPC 2.0 over stdio with LSP-style framing, stateless engine** (full text in every request).
2. **Language Server Protocol** with document sync. More standard, more machinery than v1 needs.
3. **gRPC / HTTP on localhost.** Ports, firewalls, more setup.

## Decision

Option 1, as specified in [diagram-contract.md 6](../diagram-contract.md#6-host--engine-json-rpc). .NET side: `StreamJsonRpc`; TypeScript side: `vscode-jsonrpc`. The engine keeps no document state; every request carries text and document version.

## Consequences

- Engine restart is trivial; no sync bugs.
- `.csd` files are small, so sending the full text is cheap. If profiling shows otherwise, caching by `(uri, documentVersion)` can be added inside the engine without changing the contract.
- A language server (ADR 0008) can later be added as a second endpoint of the same process.
