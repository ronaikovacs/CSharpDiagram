import { ErrorCodes, type DiagramModel, type EditParams, type EditResult, type HostMessage, type RenderParams, type RenderResult, type TextEdit } from "@csd/contract";
import { ResponseError } from "vscode-jsonrpc/node";
import { describe, expect, it, vi } from "vitest";
import { DiagramSession, type SessionEngine } from "../src/diagramSession";
import { metrics } from "./engine";

const model = { boxes: [], edges: [], notes: [], hidden: [], bounds: { x: 0, y: 0, width: 1, height: 1 } } as unknown as DiagramModel;
const settings = { typeLevelEdgeForm: "generic", jogThreshold: 4, minStub: 10 } as const;
const moveBox = { kind: "moveBox", box: "S.T", x: 1, y: 2 } as const;
const anEdit: TextEdit = { range: { start: { line: 0, character: 0 }, end: { line: 0, character: 0 } }, newText: "x" };

function setup(engine: Partial<SessionEngine> = {}, applyResult = true) {
  let version = 1;
  const posted: HostMessage[] = [];
  const applied: TextEdit[][] = [];
  const opened: unknown[] = [];
  const log: string[] = [];
  const render = vi.fn((p: RenderParams, _token?: { isCancellationRequested: boolean }): Promise<RenderResult> => Promise.resolve({ documentVersion: p.documentVersion, diagnostics: [], model }));
  const edit = vi.fn((p: EditParams): Promise<EditResult> => Promise.resolve({ documentVersion: p.documentVersion, edits: [anEdit] }));
  const session = new DiagramSession({
    document: {
      uri: "file:///a.csd",
      version: () => version,
      text: () => `text v${version}`,
      applyEdits: (edits) => {
        applied.push(edits);
        return Promise.resolve(applyResult);
      },
    },
    engine: { render: engine.render ?? render, edit: engine.edit ?? edit },
    post: (m) => posted.push(m),
    settings: () => settings,
    openAsCode: (range) => opened.push(range),
    export: (format) => opened.push(format),
    pullIn: (names) => opened.push(names),
    log: (l) => log.push(l),
    debounceMs: 0,
  });
  return {
    session,
    posted,
    applied,
    opened,
    log,
    render,
    edit,
    bump: () => {
      version++;
    },
    types: () => posted.map((m) => (m.type === "editRejected" ? `editRejected:${m.reason}` : m.type)),
  };
}

async function ready(s: ReturnType<typeof setup>) {
  await s.session.receive({ type: "ready", metrics });
}

describe("DiagramSession", () => {
  it("ready → render with the canvas metrics → model", async () => {
    const s = setup();
    await ready(s);
    expect(s.render).toHaveBeenCalledWith({ uri: "file:///a.csd", documentVersion: 1, text: "text v1", metrics }, expect.anything());
    expect(s.posted).toEqual([{ type: "model", documentVersion: 1, diagnostics: [], model }]);
    expect(s.session.model).toBe(model);
  });

  it("unreadable text → model without model, the last model is kept", async () => {
    const diagnostics = [{ range: { start: { line: 0, character: 0 }, end: { line: 0, character: 1 } }, severity: "error", code: "CS1002", message: "; expected" }] as const;
    const s = setup();
    await ready(s);
    s.render.mockResolvedValueOnce({ documentVersion: 1, diagnostics: [...diagnostics] });
    await s.session.render();
    expect(s.posted.at(-1)).toEqual({ type: "model", documentVersion: 1, diagnostics });
    expect(s.session.model).toBe(model);
  });

  it("engine down → model without model and a host diagnostic", async () => {
    const s = setup({ render: () => Promise.reject(new Error("CSD needs the .NET 10 runtime.")) });
    await ready(s);
    expect(s.posted).toEqual([{ type: "model", documentVersion: 1, diagnostics: [expect.objectContaining({ code: "CSD-HOST", message: "CSD needs the .NET 10 runtime." })] }]);
  });

  it("text changes render once after the debounce", async () => {
    vi.useFakeTimers();
    try {
      const s = setup();
      await ready(s);
      s.bump();
      s.session.documentChanged();
      s.bump();
      s.session.documentChanged();
      await vi.runAllTimersAsync();
      expect(s.render).toHaveBeenCalledTimes(2);
      expect(s.posted.at(-1)).toMatchObject({ type: "model", documentVersion: 3 });
    } finally {
      vi.useRealTimers();
    }
  });

  it("a render result older than the document is dropped", async () => {
    const s = setup();
    await ready(s);
    s.render.mockImplementationOnce((p) => {
      s.bump();
      return Promise.resolve({ documentVersion: p.documentVersion, diagnostics: [], model });
    });
    await s.session.render();
    expect(s.posted).toHaveLength(1);
  });

  it("edit → diagram/edit with the settings → edits applied as one change; the change brings the model", async () => {
    const s = setup();
    await ready(s);
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.edit).toHaveBeenCalledWith({ uri: "file:///a.csd", documentVersion: 1, text: "text v1", metrics, edit: moveBox, settings });
    expect(s.applied).toEqual([[anEdit]]);
    expect(s.types()).toEqual(["model"]);

    s.bump();
    s.session.documentChanged();
    await vi.waitFor(() => expect(s.types()).toEqual(["model", "model"]));
  });

  it("pullIn asks the host to look for the box's references; a box without them does nothing (T-0112)", async () => {
    const s = setup();
    await ready(s);
    const box = { id: "S.T", references: ["Money"] } as unknown as DiagramModel["boxes"][number];
    s.render.mockResolvedValueOnce({ documentVersion: 2, diagnostics: [], model: { ...model, boxes: [box] } });
    s.bump();
    s.session.documentChanged();
    await vi.waitFor(() => expect(s.types()).toEqual(["model", "model"]));
    await s.session.receive({ type: "pullIn", box: box.id });
    await s.session.receive({ type: "pullIn", box: "S.Nope" });
    expect(s.opened).toEqual([["Money"]]);
  });

  it("Arrange All from the Command Palette sends one arrange edit for the current version (T-0111)", async () => {
    const s = setup();
    await ready(s);
    await s.session.arrangeAll();
    expect(s.edit).toHaveBeenCalledWith({ uri: "file:///a.csd", documentVersion: 1, text: "text v1", metrics, edit: { kind: "arrange" }, settings });
    expect(s.applied).toEqual([[anEdit]]);
  });

  it("renamed ids from the engine reach the canvas before the new model (D-110)", async () => {
    const ids = [{ from: "S.T::a", to: "S.T::b" }];
    const s = setup({ edit: (p) => Promise.resolve({ documentVersion: p.documentVersion, edits: [anEdit], renamed: ids }) });
    await ready(s);
    await s.session.receive({ type: "edit", documentVersion: 1, edit: { kind: "renameMember", member: "S.T::a", name: "b" } });
    expect(s.posted.at(-1)).toEqual({ type: "renamed", ids });
    expect(s.applied).toEqual([[anEdit]]);
  });

  it("added ids from the engine are selected (D-153)", async () => {
    const s = setup({ edit: (p) => Promise.resolve({ documentVersion: p.documentVersion, edits: [anEdit], added: ["S.T::b"] }) });
    await ready(s);
    await s.session.receive({ type: "edit", documentVersion: 1, edit: { kind: "addMember", box: "S.T", member: { kind: "field", name: "b", access: "private", type: "int" } } });
    expect(s.posted.at(-1)).toEqual({ type: "select", ids: ["S.T::b"] });
    expect(s.applied).toEqual([[anEdit]]);
  });

  it("an edit for an older version is stale: editRejected + the current model", async () => {
    const s = setup();
    await ready(s);
    s.bump();
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.edit).not.toHaveBeenCalled();
    expect(s.types()).toEqual(["model", "editRejected:stale", "model"]);
  });

  it("the text changes while the engine edits: stale, nothing applied", async () => {
    const s = setup();
    await ready(s);
    s.edit.mockImplementationOnce((p) => {
      s.bump();
      return Promise.resolve({ documentVersion: p.documentVersion, edits: [anEdit] });
    });
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.applied).toEqual([]);
    expect(s.types()).toEqual(["model", "editRejected:stale", "model"]);
  });

  it.each([ErrorCodes.invalidEdit, ErrorCodes.unreadableText])("engine error %i → editRejected invalid with the message", async (code) => {
    const s = setup({ edit: () => Promise.reject(new ResponseError(code, "Unknown id 'S.T'.")) });
    await ready(s);
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.posted.at(-1)).toEqual({ type: "editRejected", reason: "invalid", message: "Unknown id 'S.T'." });
    expect(s.log).toEqual([]);
  });

  it("no text edits → the current model again at once (P-03)", async () => {
    const s = setup();
    await ready(s);
    s.edit.mockResolvedValueOnce({ documentVersion: 1, edits: [] });
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.posted).toEqual([s.posted[0], s.posted[0]]);
    expect(s.render).toHaveBeenCalledTimes(1);
  });

  it("VS Code refuses the edit → editRejected and the model again", async () => {
    const s = setup({}, false);
    await ready(s);
    await s.session.receive({ type: "edit", documentVersion: 1, edit: moveBox });
    expect(s.types()).toEqual(["model", "editRejected:invalid", "model"]);
  });

  it("theme is sent after ready and on change; select waits for the first model", async () => {
    const s = setup();
    s.session.theme("dark");
    s.session.select(["S.T"]);
    expect(s.posted).toEqual([]);
    await ready(s);
    expect(s.types()).toEqual(["theme", "model", "select"]);
    s.session.theme("light");
    expect(s.posted.at(-1)).toEqual({ type: "theme", kind: "light" });
  });

  it("openAsCode, export and metricsChanged", async () => {
    const s = setup();
    await ready(s);
    const range = { start: { line: 3, character: 0 }, end: { line: 3, character: 9 } };
    await s.session.receive({ type: "openAsCode", range });
    await s.session.receive({ type: "export", format: "svg" });
    expect(s.opened).toEqual([range, "svg"]);
    await s.session.receive({ type: "metricsChanged", metrics: { ...metrics, charWidth: 7 } });
    expect(s.render).toHaveBeenLastCalledWith(expect.objectContaining({ metrics: { ...metrics, charWidth: 7 } }), expect.anything());
  });

  it("a newer render cancels the older one", async () => {
    const s = setup();
    await ready(s);
    let first: { isCancellationRequested: boolean } | undefined;
    s.render.mockImplementationOnce((p, token) => {
      first = token;
      return new Promise((resolve) => setTimeout(() => resolve({ documentVersion: p.documentVersion, diagnostics: [], model }), 20));
    });
    const older = s.session.render();
    await s.session.render();
    await older;
    expect(first?.isCancellationRequested).toBe(true);
    expect(s.types()).toEqual(["model", "model"]);
  });

  it("after a webview reload (ready again) select waits for the new model", async () => {
    const s = setup();
    await ready(s);
    const reload = s.session.receive({ type: "ready", metrics });
    s.session.select(["S.T"]);
    await reload;
    expect(s.types()).toEqual(["model", "model", "select"]);
  });

  it("nothing is posted after dispose", async () => {
    const s = setup();
    await ready(s);
    s.session.dispose();
    await s.session.render();
    s.session.theme("dark");
    expect(s.posted).toHaveLength(1);
  });
});
