import { describe, expect, it } from "vitest";
import { RETRY, RUNTIME_MISSING, RuntimeLocator, type RuntimePorts } from "../src/runtime";

function ports(answers: { findPath?: unknown[]; acquire?: unknown[]; errors?: (string | undefined)[] }) {
  const calls: string[] = [];
  const p: RuntimePorts = {
    execute: <T>(command: string) => {
      calls.push(command);
      const next = (command === "dotnet.findPath" ? answers.findPath : answers.acquire)?.shift();
      return next instanceof Error ? Promise.reject(next) : Promise.resolve(next as T | undefined);
    },
    withProgress: (title, task) => {
      calls.push(`progress:${title}`);
      return task();
    },
    showError: (message) => {
      calls.push(`error:${message}`);
      return Promise.resolve(answers.errors?.shift());
    },
    log: () => {},
  };
  return { p, calls };
}

describe("RuntimeLocator", () => {
  it("uses an installed runtime without downloading", async () => {
    const { p, calls } = ports({ findPath: [{ dotnetPath: "C:/dotnet/dotnet.exe" }] });
    const locator = new RuntimeLocator("ronaikovacs.csd-vscode", p);
    expect(await locator.locate()).toBe("C:/dotnet/dotnet.exe");
    expect(await locator.locate()).toBe("C:/dotnet/dotnet.exe");
    expect(calls).toEqual(["dotnet.findPath"]);
  });

  it("acquires with progress when none is installed", async () => {
    const { p, calls } = ports({ findPath: [undefined], acquire: [{ dotnetPath: "/acquired/dotnet" }] });
    expect(await new RuntimeLocator("x", p).locate()).toBe("/acquired/dotnet");
    expect(calls).toEqual(["dotnet.findPath", "progress:CSD: downloading the .NET runtime…", "dotnet.acquire"]);
  });

  it("failure returns at once with one message; Retry notifies the listeners, and the next call looks again", async () => {
    const { p, calls } = ports({ findPath: [new Error("no tool"), undefined], acquire: [undefined, { dotnetPath: "/d" }], errors: [RETRY] });
    const locator = new RuntimeLocator("x", p);
    const retried = new Promise<void>((resolve) => locator.onRetry(resolve));
    expect(await locator.locate()).toBeUndefined();
    expect(calls.filter((c) => c === `error:${RUNTIME_MISSING}`)).toHaveLength(1);
    await retried;
    expect(await locator.locate()).toBe("/d");
  });

  it("an unanswered message does not block locate", async () => {
    const { p } = ports({ findPath: [undefined], acquire: [undefined] });
    p.showError = () => new Promise(() => {});
    expect(await new RuntimeLocator("x", p).locate()).toBeUndefined();
  });

  it("a failure is remembered (no new download or message) until reset", async () => {
    const { p, calls } = ports({ findPath: [undefined, { dotnetPath: "/later" }], acquire: [undefined], errors: [undefined] });
    const locator = new RuntimeLocator("x", p);
    expect(await locator.locate()).toBeUndefined();
    expect(await locator.locate()).toBeUndefined();
    expect(calls.filter((c) => c === "dotnet.findPath")).toHaveLength(1);
    expect(calls.filter((c) => c.startsWith("error:"))).toHaveLength(1);
    locator.reset();
    expect(await locator.locate()).toBe("/later");
  });
});
