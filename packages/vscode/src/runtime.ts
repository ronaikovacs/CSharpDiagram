// RuntimeLocator: finds or acquires the .NET 10 runtime through the .NET Install Tool (spike T-0006). The VS Code calls
// come in as ports, so this file has no `vscode` import (D-53); extension.ts supplies them.

export interface RuntimePorts {
  /** `vscode.commands.executeCommand`. */
  execute<T>(command: string, ...args: unknown[]): PromiseLike<T | undefined>;
  /** Runs `task` with a progress notification (`vscode.window.withProgress`). */
  withProgress<T>(title: string, task: () => PromiseLike<T>): PromiseLike<T>;
  /** An error message with actions; resolves to the chosen action. */
  showError(message: string, ...actions: string[]): PromiseLike<string | undefined>;
  log(line: string): void;
}

export const RUNTIME_VERSION = "10.0";
export const RETRY = "Retry";
export const RUNTIME_MISSING = "CSD needs the .NET 10 runtime.";

interface DotnetResult {
  dotnetPath?: string;
}

export class RuntimeLocator {
  private path: string | undefined;
  private pending: Promise<string | undefined> | undefined;
  /** A failed lookup is remembered until Retry or `reset`, so renders do not start a download each time. */
  private failed = false;
  private readonly retryListeners: (() => void)[] = [];

  constructor(
    private readonly extensionId: string,
    private readonly ports: RuntimePorts,
  ) {}

  /** Called when the user picks Retry on the "needs .NET" message: callers render again (and so look again). */
  onRetry(listener: () => void): void {
    this.retryListeners.push(listener);
  }

  /** Forgets a failed lookup (Restart Engine): the next `locate` looks again. */
  reset(): void {
    this.failed = false;
  }

  /** The `dotnet` path, or undefined when there is none. Cached after success; after a failure undefined at once until
   *  Retry or `reset`. */
  locate(): Promise<string | undefined> {
    if (this.path !== undefined) {
      return Promise.resolve(this.path);
    }

    if (this.failed) {
      return Promise.resolve(undefined);
    }

    this.pending ??= this.find().finally(() => {
      this.pending = undefined;
    });
    return this.pending;
  }

  private async find(): Promise<string | undefined> {
    const path = (await this.tryFindPath()) ?? (await this.tryAcquire());
    if (path !== undefined) {
      this.ports.log(`using .NET at ${path}`);
      this.path = path;
      return path;
    }

    this.failed = true;
    // The Install Tool has shown its own error; we add one message with Retry (spike T-0006). Not awaited: a message left
    // open must not hold up the diagrams, which show the error state at once.
    void Promise.resolve(this.ports.showError(RUNTIME_MISSING, RETRY)).then((choice) => {
      if (choice === RETRY) {
        this.failed = false;
        this.retryListeners.forEach((listener) => listener());
      }
    });
    return undefined;
  }

  private async tryFindPath(): Promise<string | undefined> {
    try {
      const result = await this.ports.execute<DotnetResult>("dotnet.findPath", {
        acquireContext: { version: RUNTIME_VERSION, requestingExtensionId: this.extensionId, mode: "runtime", architecture: process.arch },
        versionSpecRequirement: "greater_than_or_equal",
        rejectPreviews: true,
      });
      return result?.dotnetPath;
    } catch (error) {
      this.ports.log(`dotnet.findPath failed: ${String(error)}`);
      return undefined;
    }
  }

  private async tryAcquire(): Promise<string | undefined> {
    try {
      const result = await this.ports.withProgress("CSD: downloading the .NET runtime…", () =>
        this.ports.execute<DotnetResult>("dotnet.acquire", { version: RUNTIME_VERSION, requestingExtensionId: this.extensionId, mode: "runtime" }),
      );
      return result?.dotnetPath;
    } catch (error) {
      this.ports.log(`dotnet.acquire failed: ${String(error)}`);
      return undefined;
    }
  }
}
