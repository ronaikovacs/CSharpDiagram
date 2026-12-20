// Composition root: output channel, runtime locator, one engine client, the diagram editor and the commands.
import type { EditParams, HostMessage, RenderParams } from "@csd/contract";
import * as vscode from "vscode";
import type { CancellationToken } from "vscode-jsonrpc/node";
import { DiagnosticsPublisher } from "./diagnostics";
import { DiagramEditorProvider, VIEW_TYPE, openAsCode } from "./diagramEditor";
import type { DiagramSession, SessionEngine } from "./diagramSession";
import { registerConversionCommands } from "./conversionCommands";
import { registerExportCommand } from "./exportCommand";
import { EngineClient, EngineUnavailableError } from "./engineClient";
import { RuntimeLocator } from "./runtime";

const RESTART = "Restart Engine";

let engine: EngineClient | undefined;

/** Returned by `activate` in test mode only (T-0047): the tests drive sessions as the canvas would. */
export interface CsdTestApi {
  sessions(uri: vscode.Uri): DiagramSession[];
  sent(uri: vscode.Uri): HostMessage[];
  engineProcessId(): number | undefined;
}

export function activate(context: vscode.ExtensionContext): CsdTestApi | undefined {
  const output = vscode.window.createOutputChannel("CSD");
  const testMode = context.extensionMode === vscode.ExtensionMode.Test;
  const log = (line: string) => {
    output.appendLine(line);
    if (testMode) {
      // The test runner prints the console, not output channels.
      console.log(`[CSD ${new Date().toISOString()}] ${line}`);
    }
  };
  const runtime = new RuntimeLocator(context.extension.id, {
    execute: (command, ...args) => vscode.commands.executeCommand(command, ...args),
    withProgress: (title, task) => vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title }, task),
    showError: (message, ...actions) => vscode.window.showErrorMessage(message, ...actions),
    log,
  });
  const client = new EngineClient({ dotnet: () => runtime.locate(), engineDll: context.asAbsolutePath("engine/Csd.Engine.dll"), log });
  engine = client;

  let provider: DiagramEditorProvider | undefined;
  let diagnostics: DiagnosticsPublisher | undefined;
  const renderAll = () => {
    provider?.renderAll();
    diagnostics?.refreshAll();
  };
  const restart = () => {
    client.reset();
    runtime.reset();
    log("engine restart requested");
    renderAll();
  };

  // D-55: when the restart limit is hit, one error message offers Restart Engine (not one per render).
  let restartOffered = false;
  const offerRestart = <T>(promise: Promise<T>): Promise<T> =>
    promise.catch((error: unknown) => {
      if (error instanceof EngineUnavailableError && error.reason === "restarts" && !restartOffered) {
        restartOffered = true;
        void vscode.window.showErrorMessage(`${error.message} See the CSD output for details.`, RESTART).then((choice) => {
          restartOffered = false;
          if (choice === RESTART) {
            restart();
          }
        });
      }

      throw error;
    });
  const sessionEngine: SessionEngine = {
    render: (params: RenderParams, token?: CancellationToken) => offerRestart(client.render(params, token)),
    edit: (params: EditParams) => offerRestart(client.edit(params)),
  };

  provider = new DiagramEditorProvider(context.extensionUri, sessionEngine, log, testMode);
  diagnostics = new DiagnosticsPublisher(sessionEngine, log);
  runtime.onRetry(renderAll);

  context.subscriptions.push(
    output,
    provider,
    diagnostics,
    vscode.window.registerCustomEditorProvider(VIEW_TYPE, provider, { webviewOptions: { retainContextWhenHidden: true } }),
    vscode.commands.registerCommand("csd.openAsCode", (uri?: vscode.Uri) => {
      const target = uri ?? activeDiagramUri();
      return target === undefined ? undefined : openAsCode(target);
    }),
    vscode.commands.registerCommand("csd.revealInDiagram", () => {
      const editor = vscode.window.activeTextEditor;
      // By extension, not language id: users may map *.csd to csharp (files.associations).
      if (editor === undefined || !editor.document.uri.path.toLowerCase().endsWith(".csd")) {
        return undefined;
      }

      const { line, character } = editor.selection.active;
      return provider.reveal(editor.document, { line, character });
    }),
    vscode.commands.registerCommand("csd.restartEngine", restart),
    vscode.commands.registerCommand("csd.arrangeAll", (uri?: vscode.Uri) => {
      const target = uri instanceof vscode.Uri ? uri : activeDiagramUri();
      if (target === undefined) {
        void vscode.window.showInformationMessage("CSD: open a diagram to arrange it.");
        return undefined;
      }

      // One ready canvas is enough: the edit changes the document, and every canvas of it renders again.
      const session = provider.sessionsOf(target).find((s) => s.textMetrics !== undefined);
      if (session === undefined) {
        void vscode.window.showInformationMessage("CSD: the diagram is still loading; try again in a moment.");
        return undefined;
      }

      return session.arrangeAll();
    }),
    ...registerConversionCommands(
      {
        create: (params) => offerRestart(client.create(params)),
        addTypes: (params) => offerRestart(client.addTypes(params)),
        update: (params) => offerRestart(client.update(params)),
        skeleton: (params) => offerRestart(client.skeleton(params)),
      },
      activeDiagramUri,
      log,
    ),
    registerExportCommand(
      { export: (params) => offerRestart(client.export(params)) },
      activeDiagramUri,
      (uri) => provider.metricsOf(uri),
      log,
    ),
  );

  const editor = provider;
  return testMode ? { sessions: (uri) => editor.sessionsOf(uri), sent: (uri) => editor.sentTo(uri), engineProcessId: () => client.processId } : undefined;
}

export function deactivate(): Promise<void> | undefined {
  const running = engine;
  engine = undefined;
  return running?.dispose();
}

function activeDiagramUri(): vscode.Uri | undefined {
  const input = vscode.window.tabGroups.activeTabGroup.activeTab?.input;
  return input instanceof vscode.TabInputCustom && input.viewType === VIEW_TYPE ? input.uri : undefined;
}
