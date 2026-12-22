import { readFileSync } from "node:fs";
import { ErrorCodes } from "@csd/contract";
import { ResponseError } from "vscode-jsonrpc/node";
import { afterEach, describe, expect, it } from "vitest";
import { EngineClient, EngineUnavailableError, MAX_EXITS } from "../src/engineClient";
import { engineDll, fixtureText, goldenModel, metrics } from "./engine";

const settings = { typeLevelEdgeForm: "generic", jogThreshold: 4, minStub: 10 } as const;
const render = { uri: "file:///a.csd", documentVersion: 1, text: fixtureText, metrics };

const clients: EngineClient[] = [];
function client(options: Partial<ConstructorParameters<typeof EngineClient>[0]> = {}) {
  const log: string[] = [];
  const c = new EngineClient({ dotnet: () => Promise.resolve("dotnet"), engineDll, log: (l) => log.push(l), client: "test", ...options });
  clients.push(c);
  return { c, log };
}

async function killAndWait(c: EngineClient, log: string[]) {
  const exits = log.filter((l) => l.startsWith("engine exited")).length;
  process.kill(c.processId!);
  await expect.poll(() => log.filter((l) => l.startsWith("engine exited")).length, { timeout: 5000 }).toBe(exits + 1);
}

afterEach(async () => {
  await Promise.all(clients.splice(0).map((c) => c.dispose()));
});

describe("EngineClient", () => {
  it("renders the fixture like the golden model", async () => {
    const { c } = client();
    const result = await c.render(render);
    expect(JSON.parse(JSON.stringify(result))).toEqual(goldenModel);
  });

  it("reports the extension's version (ADR 0013)", async () => {
    const { c, log } = client();
    await c.render(render);
    const manifest = JSON.parse(readFileSync(new URL("../package.json", import.meta.url), "utf8")) as { version: string };
    const version = manifest.version.split("-")[0]!; // The engine's version has no pre-release suffix (Directory.Build.props).
    expect(log.some((l) => l.startsWith(`engine ${version}+`) || l.startsWith(`engine ${version} `))).toBe(true);
  });

  it("edits return text edits; an unknown id is invalidEdit (-32012)", async () => {
    const { c } = client();
    const edit = await c.edit({ ...render, edit: { kind: "moveBox", box: "Examples.AbstractFactory.Application", x: 60, y: 40 }, settings });
    expect(edit.edits.length).toBeGreaterThan(0);

    const error = await c.edit({ ...render, edit: { kind: "moveBox", box: "Nope", x: 1, y: 2 }, settings }).catch((e: unknown) => e);
    expect(error).toBeInstanceOf(ResponseError);
    expect((error as ResponseError<unknown>).code).toBe(ErrorCodes.invalidEdit);
  });

  it("starts a new process after the engine dies", async () => {
    const { c, log } = client();
    await c.render(render);
    const first = c.processId;
    await killAndWait(c, log);
    expect(c.processId).toBeUndefined();

    await c.render(render);
    expect(c.processId).not.toBe(first);
  });

  it(`more than ${MAX_EXITS} exits within a minute make the engine unavailable until reset`, async () => {
    const { c, log } = client();
    for (let i = 0; i <= MAX_EXITS; i++) {
      await c.render(render);
      await killAndWait(c, log);
    }

    await expect(c.render(render)).rejects.toMatchObject({ name: "EngineUnavailableError", reason: "restarts" });
    c.reset();
    await expect(c.render(render)).resolves.toBeDefined();
  }, 30_000);

  it("dispose shuts the engine down with exit code 0", async () => {
    const { c, log } = client();
    await c.render(render);
    await c.dispose();
    expect(log).toContain("engine exited (code 0)");
    await expect(c.render(render)).rejects.toMatchObject({ reason: "stopped" });
  });

  it("a dotnet that cannot start counts towards the restart limit", async () => {
    const { c, log } = client({ dotnet: () => Promise.resolve("no-such-dotnet-executable") });
    for (let i = 0; i <= MAX_EXITS; i++) {
      await expect(c.render(render)).rejects.not.toBeInstanceOf(EngineUnavailableError);
    }

    await expect(c.render(render)).rejects.toBeInstanceOf(EngineUnavailableError);
    expect(log.filter((l) => l.startsWith("engine failed to start"))).toHaveLength(MAX_EXITS + 1);
  });

  it("no runtime → EngineUnavailableError", async () => {
    const { c } = client({ dotnet: () => Promise.resolve(undefined) });
    await expect(c.render(render)).rejects.toMatchObject({ message: "CSD needs the .NET 10 runtime.", reason: "runtime" });
  });

  it("engine stderr reaches the log", async () => {
    const { c, log } = client();
    await c.render(render);
    expect(log.some((l) => l.includes("started (pid"))).toBe(true);
  });
});
