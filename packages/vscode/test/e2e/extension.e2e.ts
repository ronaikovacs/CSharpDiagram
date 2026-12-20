// Integration tests in a real VS Code (T-0047). The canvas is not driven by mouse: the tests send its messages to the
// panel's DiagramSession through the test API, exactly as the webview would.
import * as assert from "node:assert/strict";
import type { DiagramModel, Range } from "@csd/contract";
import * as vscode from "vscode";
import type { DiagramSession } from "../../src/diagramSession";
import type { CsdTestApi } from "../../src/extension";

const VIEW_TYPE = "csd.diagram";

function file(name: string): vscode.Uri {
  return vscode.Uri.joinPath(vscode.workspace.workspaceFolders![0]!.uri, name);
}

async function api(): Promise<CsdTestApi> {
  const extension =
    vscode.extensions.getExtension<CsdTestApi>("ronaikovacs.csd-vscode");
  assert.ok(extension, "extension ronaikovacs.csd-vscode not found");
  const result = await extension.activate();
  assert.ok(result, "no test API (extension not in test mode)");
  return result;
}

async function until<T>(
  probe: () => T | undefined | false | null,
  what: string,
  ms = 30_000,
): Promise<T> {
  const end = Date.now() + ms;
  for (;;) {
    const value = probe();
    if (value !== undefined && value !== false && value !== null) {
      return value;
    }

    if (Date.now() > end) {
      throw new Error(`timed out waiting for ${what}`);
    }

    await new Promise((r) => setTimeout(r, 50));
  }
}

/** Opens the diagram and waits until its canvas has a model (the webview is up and the engine answered). */
async function openDiagram(
  uri: vscode.Uri,
): Promise<{
  session: DiagramSession;
  model: DiagramModel;
  document: vscode.TextDocument;
}> {
  const testApi = await api();
  await vscode.commands.executeCommand("vscode.openWith", uri, VIEW_TYPE);
  const session = await until(
    () => testApi.sessions(uri).find((s) => s.model !== undefined),
    "a diagram model",
  );
  const document = await vscode.workspace.openTextDocument(uri);
  return { session, model: session.model!, document };
}

async function moveBox(
  session: DiagramSession,
  document: vscode.TextDocument,
  box: string,
  x: number,
  y: number,
): Promise<void> {
  const before = document.getText();
  await session.receive({
    type: "edit",
    documentVersion: document.version,
    edit: { kind: "moveBox", box, x, y },
  });
  await until(() => document.getText() !== before, "the edit in the text");
}

async function closeAll(): Promise<void> {
  await vscode.commands.executeCommand("workbench.action.closeAllEditors");
}

export const cases: [string, () => Promise<void>][] = [
  [
    "a .csd opens in the diagram editor by default (T-0046)",
    async () => {
      await closeAll();
      await vscode.commands.executeCommand(
        "vscode.open",
        file("AbstractFactory.csd"),
      );
      await until(() => {
        const input = vscode.window.tabGroups.activeTabGroup.activeTab?.input;
        return (
          input instanceof vscode.TabInputCustom && input.viewType === VIEW_TYPE
        );
      }, "the diagram tab");
      // Closing the first webview while VS Code starts can leave the next one blank on Windows (T-0127, D-208).
      const testApi = await api();
      await until(
        () =>
          testApi
            .sessions(file("AbstractFactory.csd"))
            .some((s) => s.model !== undefined),
        "the first diagram's model",
      );
    },
  ],
  [
    "dragging a box changes Position in the text; one undo restores it",
    async () => {
      await closeAll();
      const uri = file("AbstractFactory.csd");
      const { session, model, document } = await openDiagram(uri);
      const box = model.boxes.find((b) => b.id.endsWith("WinFactory"));
      assert.ok(box);
      const before = document.getText();
      await moveBox(session, document, box.id, 600, 300);
      assert.match(document.getText(), /Position\(600, 300\)/);
      await vscode.commands.executeCommand("undo");
      await until(
        () => document.getText() === before,
        "undo to restore the text",
      );
    },
  ],
  [
    "a theme change reaches the canvas",
    async () => {
      const testApi = await api();
      const uri = file("AbstractFactory.csd");
      await openDiagram(uri);
      const config = vscode.workspace.getConfiguration("workbench");
      const previous = config.get<string>("colorTheme");
      try {
        // Only messages sent after each change count (earlier cases may have recorded theme messages).
        const themeSince = (from: number, kind: string) =>
          testApi
            .sent(uri)
            .slice(from)
            .some((m) => m.type === "theme" && m.kind === kind);
        let from = testApi.sent(uri).length;
        await config.update(
          "colorTheme",
          "Default High Contrast",
          vscode.ConfigurationTarget.Global,
        );
        await until(
          () => themeSince(from, "highContrast"),
          "a highContrast theme message",
        );
        from = testApi.sent(uri).length;
        await config.update(
          "colorTheme",
          "Default Light Modern",
          vscode.ConfigurationTarget.Global,
        );
        await until(() => themeSince(from, "light"), "a light theme message");
      } finally {
        await config.update(
          "colorTheme",
          previous,
          vscode.ConfigurationTarget.Global,
        );
      }
    },
  ],
  [
    "Go to Code opens the text with the member's range selected",
    async () => {
      await closeAll();
      const uri = file("AbstractFactory.csd");
      const { session, model } = await openDiagram(uri);
      const line = model.boxes.flatMap((b) =>
        b.compartments.flatMap((c) => c.lines),
      )[0];
      assert.ok(line);
      const range: Range = line.source;
      await session.receive({ type: "openAsCode", range });
      const editor = await until(() => {
        const e = vscode.window.activeTextEditor;
        return e?.document.uri.toString() === uri.toString() ? e : undefined;
      }, "the text editor");
      await until(
        () =>
          editor.selection.start.line === range.start.line &&
          editor.selection.end.character === range.end.character,
        "the selection",
      );
    },
  ],
  [
    "a syntax error shows in Problems; fixing it clears it",
    async () => {
      await closeAll();
      const uri = file("Broken.csd");
      const document = await vscode.workspace.openTextDocument(uri);
      const csdErrors = () =>
        vscode.languages
          .getDiagnostics(uri)
          .filter(
            (d) =>
              d.source === "csd" &&
              d.severity === vscode.DiagnosticSeverity.Error,
          );
      const errors = await until(
        () => csdErrors().length > 0 && csdErrors(),
        "csd errors",
      );
      const brokenLine = document
        .getText()
        .split("\n")
        .findIndex((l) => l.includes("IGuiFactory ("));
      assert.equal(errors[0]!.range.start.line, brokenLine);
      const edit = new vscode.WorkspaceEdit();
      const at = document.lineAt(brokenLine).text.indexOf(" (");
      edit.delete(uri, new vscode.Range(brokenLine, at, brokenLine, at + 2));
      assert.ok(await vscode.workspace.applyEdit(edit));
      await until(() => csdErrors().length === 0, "the errors to clear");
    },
  ],
  [
    "Create .csd writes the diagram of the code and opens it (T-0053)",
    async () => {
      await closeAll();
      const target = file("Created.csd");
      try {
        await vscode.commands.executeCommand(
          "csd.createCsd",
          file("code/AbstractFactory.cs"),
          [file("code/AbstractFactory.cs")],
          target,
        );
        const text = new TextDecoder().decode(
          await vscode.workspace.fs.readFile(target),
        );
        assert.match(
          text,
          /\[diagram: Version\("0\.2"\), Include\("Examples\.AbstractFactory\.\*"\)\]/,
        );
        assert.match(
          text,
          /public record AppConfig\n\{\n {4}public string OS \{ get; init; \}/,
        );
        await until(() => {
          const input = vscode.window.tabGroups.activeTabGroup.activeTab?.input;
          return (
            input instanceof vscode.TabInputCustom &&
            input.viewType === VIEW_TYPE &&
            input.uri.toString() === target.toString()
          );
        }, "the new diagram");
      } finally {
        await closeAll();
        await vscode.workspace.fs
          .delete(target)
          .then(undefined, () => undefined);
      }
    },
  ],
  [
    "Add to Diagram and Update from Code edit the diagram; undo restores it (T-0053)",
    async () => {
      await closeAll();
      const extra = file("code/Extra.cs");
      await vscode.workspace.fs.writeFile(
        extra,
        new TextEncoder().encode(
          "namespace Examples.AbstractFactory;\npublic class Extra { public void Run() { } }\n",
        ),
      );
      try {
        const uri = file("AbstractFactory.csd");
        const { document } = await openDiagram(uri);
        const before = document.getText();
        await vscode.commands.executeCommand("csd.addToDiagram", extra, [
          extra,
        ]);
        await until(
          () => document.getText().includes("public class Extra"),
          "Extra in the diagram",
        );
        assert.match(
          document.getText(),
          /public class Extra\r?\n\{\r?\n {4}public void Run\(\);/,
        );
        await vscode.commands.executeCommand("undo");
        await until(
          () => document.getText() === before,
          "undo of Add to Diagram",
        );

        await vscode.commands.executeCommand("csd.updateFromCode", uri);
        await until(
          () => document.getText().includes("public class Extra"),
          "Extra from Update from Code",
        );
        await vscode.commands.executeCommand("undo");
        await until(
          () => document.getText() === before,
          "undo of Update from Code",
        );
      } finally {
        await vscode.commands.executeCommand(
          "workbench.action.revertAndCloseActiveEditor",
        );
        await vscode.workspace.fs.delete(extra);
      }
    },
  ],
  [
    "a killed engine recovers on the next edit",
    async () => {
      const testApi = await api();
      await closeAll();
      const uri = file("AbstractFactory.csd");
      const { session, model, document } = await openDiagram(uri);
      const pid = await until(
        () => testApi.engineProcessId(),
        "an engine process",
      );
      process.kill(pid);
      await until(
        () => testApi.engineProcessId() !== pid,
        "the engine to exit",
      );
      const box = model.boxes.find((b) => b.id.endsWith("MacFactory"));
      assert.ok(box);
      await moveBox(session, document, box.id, 640, 320);
      assert.match(document.getText(), /Position\(640, 320\)/);
      assert.notEqual(testApi.engineProcessId(), pid);
      await vscode.commands.executeCommand("undo");
    },
  ],
  [
    "Export as SVG writes the open diagram with its canvas's metrics (T-0056)",
    async () => {
      await closeAll();
      const { session } = await openDiagram(file("AbstractFactory.csd"));
      const target = file("Exported.svg");
      try {
        await vscode.commands.executeCommand(
          "csd.exportSvg",
          file("AbstractFactory.csd"),
          target,
        );
        const svg = new TextDecoder().decode(
          await vscode.workspace.fs.readFile(target),
        );
        assert.ok(
          svg.startsWith('<?xml version="1.0" encoding="UTF-8"?>'),
          svg.slice(0, 80),
        );
        assert.match(svg, />IGuiFactory<\/text>/);
        const metrics = session.textMetrics;
        assert.ok(metrics, "the canvas reported its metrics");
        assert.ok(
          svg.includes(
            `font-family="${metrics.fontFamily.replace(/"/g, "&quot;")}"`,
          ),
          "the canvas's font",
        );
      } finally {
        await closeAll();
        await vscode.workspace.fs
          .delete(target)
          .then(undefined, () => undefined);
      }
    },
  ],
  [
    "Export as Mermaid writes a classDiagram (T-0115)",
    async () => {
      await closeAll();
      const target = file("Exported.mmd");
      try {
        await vscode.commands.executeCommand("csd.exportMermaid", file("AbstractFactory.csd"), target);
        const mermaid = new TextDecoder().decode(await vscode.workspace.fs.readFile(target));
        assert.match(mermaid, /^---\ntitle: "Abstract Factory"\n---\nclassDiagram\n/);
        assert.match(mermaid, /class IGuiFactory\["IGuiFactory"\]/);
      } finally {
        await vscode.workspace.fs.delete(target).then(undefined, () => undefined);
      }
    },
  ],
  [
    "Generate C# Skeleton writes one file per type (T-0117)",
    async () => {
      await closeAll();
      const folder = file("skeleton-out");
      try {
        await vscode.commands.executeCommand("csd.generateSkeleton", file("AbstractFactory.csd"), folder, true);
        const text = new TextDecoder().decode(await vscode.workspace.fs.readFile(vscode.Uri.joinPath(folder, "Examples", "AbstractFactory", "Application.cs")));
        assert.match(text, /namespace Examples\.AbstractFactory;/);
        assert.match(text, /throw new NotImplementedException\(\);/);
        assert.doesNotMatch(text, /Position\(/);
      } finally {
        await vscode.workspace.fs.delete(folder, { recursive: true }).then(undefined, () => undefined);
      }
    },
  ],
];
