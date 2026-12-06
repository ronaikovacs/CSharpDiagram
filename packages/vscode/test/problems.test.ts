import type { Diagnostic, RenderParams, RenderResult } from "@csd/contract";
import { describe, expect, it, vi } from "vitest";
import { EngineClient } from "../src/engineClient";
import { ProblemSeverity, ProblemsScheduler, problemSeverity, type ProblemPorts } from "../src/problems";
import { engineDll, ensureEngine, fixtureText } from "./engine";

const diagnostic = (message: string): Diagnostic => ({
  range: { start: { line: 1, character: 2 }, end: { line: 1, character: 5 } },
  severity: "error",
  code: "CSD0001",
  message,
});

function setup(render: ProblemPorts["render"]) {
  const problems = new Map<string, Diagnostic[]>();
  const log: string[] = [];
  const scheduler = new ProblemsScheduler({
    render,
    set: (uri, d) => problems.set(uri, d),
    clear: (uri) => problems.delete(uri),
    log: (l) => log.push(l),
    debounceMs: 0,
  });
  return { scheduler, problems, log };
}

function doc(text: string, version = 1) {
  const d = { uri: "file:///a.csd", v: version, t: text, version: () => d.v, text: () => d.t };
  return d;
}

describe("problemSeverity", () => {
  it("maps the contract severities to vscode.DiagnosticSeverity values", () => {
    expect(problemSeverity("error")).toBe(ProblemSeverity.Error);
    expect(problemSeverity("warning")).toBe(ProblemSeverity.Warning);
    expect(problemSeverity("info")).toBe(ProblemSeverity.Information);
    expect([ProblemSeverity.Error, ProblemSeverity.Warning, ProblemSeverity.Information]).toEqual([0, 1, 2]);
  });
});

describe("ProblemsScheduler", () => {
  const echo = (p: RenderParams): Promise<RenderResult> => Promise.resolve({ documentVersion: p.documentVersion, diagnostics: [diagnostic(p.text)] });

  it("open renders at once and publishes the diagnostics", async () => {
    const { scheduler, problems } = setup(echo);
    await scheduler.opened(doc("broken"));
    expect(problems.get("file:///a.csd")).toEqual([diagnostic("broken")]);
  });

  it("changes are debounced into one render of the newest text", async () => {
    const render = vi.fn(echo);
    const { scheduler, problems } = setup(render);
    const d = doc("v1");
    scheduler.changed(d);
    d.v = 2;
    d.t = "v2";
    scheduler.changed(d);
    await vi.waitFor(() => expect(problems.get(d.uri)).toEqual([diagnostic("v2")]));
    expect(render).toHaveBeenCalledTimes(1);
  });

  it("a result for an older version is dropped", async () => {
    let release: (() => void) | undefined;
    const render = vi.fn((p: RenderParams) =>
      p.documentVersion === 1 ? new Promise<RenderResult>((r) => (release = () => void r({ documentVersion: 1, diagnostics: [diagnostic("old")] }))) : echo(p),
    );
    const { scheduler, problems } = setup(render);
    const d = doc("v1");
    const first = scheduler.opened(d);
    d.v = 2;
    d.t = "new";
    await scheduler.opened(d);
    release?.();
    await first;
    expect(problems.get(d.uri)).toEqual([diagnostic("new")]);
  });

  it("close clears the problems and a pending render", async () => {
    const render = vi.fn(echo);
    const { scheduler, problems } = setup(render);
    const d = doc("x");
    await scheduler.opened(d);
    scheduler.changed(d);
    scheduler.closed(d.uri);
    await new Promise((r) => setTimeout(r, 10));
    expect(problems.has(d.uri)).toBe(false);
    expect(render).toHaveBeenCalledTimes(1);
  });

  it("an engine failure keeps the last problems and logs", async () => {
    const { scheduler, problems, log } = setup(echo);
    const d = doc("ok");
    await scheduler.opened(d);
    const failing = setup(() => Promise.reject(new Error("boom")));
    await failing.scheduler.opened(d);
    expect(failing.log).toEqual(["diagnostics for file:///a.csd failed: boom"]);
    expect(problems.get(d.uri)).toEqual([diagnostic("ok")]);
    expect(log).toEqual([]);
  });

  it("with the real engine: a syntax error has a range, fixing it clears it", async () => {
    ensureEngine();
    const engine = new EngineClient({ dotnet: () => Promise.resolve("dotnet"), engineDll, log: () => undefined });
    try {
      const { scheduler, problems } = setup((p) => engine.render(p));
      const d = doc(fixtureText.replace("public interface IGuiFactory", "public interface IGuiFactory ("));
      await scheduler.opened(d);
      const errors = problems.get(d.uri)!.filter((x) => x.severity === "error");
      expect(errors.length).toBeGreaterThan(0);
      expect(errors[0]!.range.start.line).toBe(fixtureText.split("\n").findIndex((l) => l.includes("public interface IGuiFactory")));
      d.v = 2;
      d.t = fixtureText;
      await scheduler.opened(d);
      expect(problems.get(d.uri)!.filter((x) => x.severity === "error")).toEqual([]);
    } finally {
      await engine.dispose();
    }
  }, 30_000);
});
