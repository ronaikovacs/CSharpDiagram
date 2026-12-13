import { describe, expect, it } from "vitest";
import {
  ErrorCodes,
  ProtocolVersion,
  type CanvasMessage,
  type EditParams,
  type HostMessage,
  type InitializeParams,
} from "../src/index";

// Exhaustive handlers: adding a message type in C# and regenerating makes these fail to compile until handled.
function handleHost(message: HostMessage): string {
  switch (message.type) {
    case "model":
      return message.model === undefined ? `errors only (${message.diagnostics.length})` : `model v${message.documentVersion}`;
    case "editRejected":
      return `rejected: ${message.reason}`;
    case "select":
      return `select ${message.ids.join(",")}`;
    case "theme":
      return `theme ${message.kind}`;
    case "renamed":
      return `renamed ${message.ids.map((r) => `${r.from}->${r.to}`).join(",")}`;
    default: {
      const unhandled: never = message;
      return unhandled;
    }
  }
}

function handleCanvas(message: CanvasMessage): string {
  switch (message.type) {
    case "ready":
    case "metricsChanged":
      return `metrics ${message.metrics.charWidth}`;
    case "edit":
      return `edit ${message.edit.kind} on v${message.documentVersion}`;
    case "openAsCode":
      return message.range === undefined ? "open" : `open at ${message.range.start.line}`;
    case "export":
      return `export ${message.format}`;
    case "pullIn":
      return `pull in for ${message.box}`;
    default: {
      const unhandled: never = message;
      return unhandled;
    }
  }
}

describe("protocol types", () => {
  it("exports the error codes and the protocol version as constants", () => {
    expect(ErrorCodes).toEqual({
      unsupportedProtocol: -32010,
      unreadableText: -32011,
      invalidEdit: -32012,
      requestCancelled: -32800,
    });
    const params: InitializeParams = { protocolVersion: ProtocolVersion.current, client: "test" };
    expect(params.protocolVersion).toBe("0.1");
  });

  it("narrows host and canvas messages on type", () => {
    expect(handleHost({ type: "theme", kind: "highContrast" })).toBe("theme highContrast");
    expect(handleHost({ type: "model", documentVersion: 2, diagnostics: [] })).toBe("errors only (0)");
    expect(handleCanvas({ type: "edit", documentVersion: 4, edit: { kind: "resetSize", box: "A" } })).toBe(
      "edit resetSize on v4",
    );
    expect(handleCanvas({ type: "openAsCode" })).toBe("open");
  });

  it("types edit params with optional grid", () => {
    const params: EditParams = {
      uri: "file:///a.csd",
      documentVersion: 1,
      text: "",
      metrics: { fontFamily: "monospace", fontSize: 11, charWidth: 6.05, lineHeight: 16, padding: 8 },
      edit: { kind: "hide", element: "A" },
      settings: { typeLevelEdgeForm: "generic", jogThreshold: 4, minStub: 20 },
    };
    expect(params.settings.grid).toBeUndefined();
  });
});
