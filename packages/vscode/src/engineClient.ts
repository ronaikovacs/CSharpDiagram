// EngineClient: the engine process and its JSON-RPC connection behind render / edit (Facade). No `vscode` import (D-53).
// One process serves every document (ADR 0004: the engine is stateless).
import { spawn, type ChildProcess } from "node:child_process";
import { createInterface } from "node:readline";
import { dirname } from "node:path";
import {
  ProtocolVersion,
  type ConvertParams,
  type ConvertResult,
  type ExportParams,
  type ExportResult,
  type CreateParams,
  type CreateResult,
  type EditParams,
  type EditResult,
  type InitializeParams,
  type InitializeResult,
  type RenderParams,
  type RenderResult,
  type SkeletonParams,
  type SkeletonResult,
} from "@csd/contract";
import {
  createMessageConnection,
  StreamMessageReader,
  StreamMessageWriter,
  type CancellationToken,
  type MessageConnection,
} from "vscode-jsonrpc/node";

export interface EngineClientOptions {
  /** Path of the `dotnet` executable (RuntimeLocator.locate); undefined = no runtime. */
  dotnet: () => Promise<string | undefined>;
  /** `<extension>/engine/Csd.Engine.dll`. */
  engineDll: string;
  /** Engine stderr lines and client events, for the output channel. */
  log: (line: string) => void;
  /** `initialize` client name (diagram-contract 6.1). */
  client?: string;
  /** Clock for the restart limit; tests replace it. */
  now?: () => number;
}

/** No runtime, or the engine stopped too often (D-55). */
export class EngineUnavailableError extends Error {
  override readonly name = "EngineUnavailableError";

  constructor(
    message: string,
    /** `runtime`: no .NET; `restarts`: D-55 limit hit (the host offers Restart Engine); `stopped`: disposed. */
    readonly reason: "runtime" | "restarts" | "stopped",
  ) {
    super(message);
  }
}

/** D-55: more than this many exits within the window make the engine unavailable until `reset`. */
export const MAX_EXITS = 3;
export const EXIT_WINDOW_MS = 60_000;
const SHUTDOWN_GRACE_MS = 2_000;

interface Running {
  process: ChildProcess;
  connection: MessageConnection;
  exited: Promise<number | null>;
}

export class EngineClient {
  private running: Running | undefined;
  private starting: Promise<Running> | undefined;
  private exits: number[] = [];
  private disposed = false;
  private readonly now: () => number;

  constructor(private readonly options: EngineClientOptions) {
    this.now = options.now ?? Date.now;
  }

  render(params: RenderParams, token?: CancellationToken): Promise<RenderResult> {
    return this.request<RenderResult>("diagram/render", params, token);
  }

  edit(params: EditParams, token?: CancellationToken): Promise<EditResult> {
    return this.request<EditResult>("diagram/edit", params, token);
  }

  /** `diagram/export`: the diagram as a standalone SVG file (D-79). */
  export(params: ExportParams): Promise<ExportResult> {
    return this.request<ExportResult>("diagram/export", params, undefined);
  }

  /** `csd/create`: a new `.csd` from C# sources (D-69). */
  create(params: CreateParams): Promise<CreateResult> {
    return this.request<CreateResult>("csd/create", params, undefined);
  }

  /** `csd/addTypes`: text edits adding the sources' types to the diagram (D-72). */
  addTypes(params: ConvertParams): Promise<ConvertResult> {
    return this.request<ConvertResult>("csd/addTypes", params, undefined);
  }

  /** `csd/update`: text edits updating the diagram from code (csd-syntax 6.2). */
  update(params: ConvertParams): Promise<ConvertResult> {
    return this.request<ConvertResult>("csd/update", params, undefined);
  }

  /** `csd/skeleton`: one C# file per type of the diagram (T-0116). */
  skeleton(params: SkeletonParams): Promise<SkeletonResult> {
    return this.request<SkeletonResult>("csd/skeleton", params, undefined);
  }

  /** The running engine's process id, if any (diagnostics and tests). */
  get processId(): number | undefined {
    return this.running?.process.pid;
  }

  /** Forgets earlier exits, so a user's "Restart Engine" gets a fresh start (D-55). */
  reset(): void {
    this.exits = [];
  }

  /** `shutdown` + `exit`; kills the process if it has not ended after 2 s. */
  async dispose(): Promise<void> {
    this.disposed = true;
    const running = this.running ?? (await this.starting?.catch(() => undefined));
    this.running = undefined;
    if (running === undefined) {
      return;
    }

    try {
      await withTimeout(running.connection.sendRequest("shutdown"), SHUTDOWN_GRACE_MS);
      await running.connection.sendNotification("exit");
    } catch (error) {
      this.options.log(`engine shutdown failed: ${String(error)}`);
    }

    const code = await withTimeout(running.exited, SHUTDOWN_GRACE_MS).catch(() => undefined);
    if (code === undefined) {
      running.process.kill();
    }
  }

  private async request<T>(method: string, params: unknown, token: CancellationToken | undefined): Promise<T> {
    const { connection } = await this.ensure();
    return token === undefined ? connection.sendRequest<T>(method, params) : connection.sendRequest<T>(method, params, token);
  }

  private ensure(): Promise<Running> {
    if (this.disposed) {
      return Promise.reject(new EngineUnavailableError("The CSD engine has been stopped.", "stopped"));
    }

    if (this.running !== undefined) {
      return Promise.resolve(this.running);
    }

    this.starting ??= this.start().finally(() => {
      this.starting = undefined;
    });
    return this.starting;
  }

  private async start(): Promise<Running> {
    const now = this.now();
    this.exits = this.exits.filter((t) => now - t < EXIT_WINDOW_MS);
    if (this.exits.length > MAX_EXITS) {
      throw new EngineUnavailableError(`The CSD engine stopped ${this.exits.length} times within a minute.`, "restarts");
    }

    const dotnet = await this.options.dotnet();
    if (dotnet === undefined) {
      throw new EngineUnavailableError("CSD needs the .NET 10 runtime.", "runtime");
    }

    const { log } = this.options;
    // The engine's own folder as working directory, never the workspace (D-84).
    const child = spawn(dotnet, [this.options.engineDll], { cwd: dirname(this.options.engineDll), stdio: ["pipe", "pipe", "pipe"], windowsHide: true });
    const spawned = new Promise<void>((resolve, reject) => {
      child.once("spawn", resolve);
      child.once("error", (error) => {
        // A process that never starts (bad path) fires no `exit`; count it, so D-55 applies here too.
        log(`engine failed to start: ${error.message}`);
        this.exits.push(this.now());
        reject(error);
      });
    });
    createInterface({ input: child.stderr! }).on("line", log);
    const connection = createMessageConnection(new StreamMessageReader(child.stdout!), new StreamMessageWriter(child.stdin!));
    const running: Running = {
      process: child,
      connection,
      exited: new Promise((resolve) =>
        child.once("exit", (code, signal) => {
          log(`engine exited (code ${code ?? "none"}${signal === null ? "" : `, signal ${signal}`})`);
          this.exits.push(this.now());
          if (this.running === running) {
            this.running = undefined;
          }

          // vscode-jsonrpc does not reject pending requests when the stream just ends (spike T-0006).
          connection.dispose();
          resolve(code);
        }),
      ),
    };
    connection.listen();

    try {
      await spawned;
      const init: InitializeParams = { protocolVersion: ProtocolVersion.current, client: this.options.client ?? "vscode" };
      const result = await connection.sendRequest<InitializeResult>("initialize", init);
      log(`engine ${result.engineVersion} started (pid ${child.pid}, protocol ${result.protocolVersion})`);
    } catch (error) {
      child.kill();
      connection.dispose();
      throw error instanceof Error ? error : new Error(String(error));
    }

    this.running = running;
    return running;
  }
}

function withTimeout<T>(promise: Promise<T>, ms: number): Promise<T> {
  return new Promise<T>((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error(`timed out after ${ms} ms`)), ms);
    promise.then(
      (value) => {
        clearTimeout(timer);
        resolve(value);
      },
      (error: unknown) => {
        clearTimeout(timer);
        reject(error instanceof Error ? error : new Error(String(error)));
      },
    );
  });
}
