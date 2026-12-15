// The conversion commands (T-0053): Create .csd, Add to Diagram, Update from Code. Thin vscode adapter around the engine
// requests (D-69) and the pure helpers in conversion.ts.
import type { ConvertParams, ConvertResult, CreateParams, CreateResult, Diagnostic, SkeletonParams, SkeletonResult, SourceFile, TextEdit } from "@csd/contract";
import * as vscode from "vscode";
import { chooseTarget, declarationsOf, limitFiles, MAX_SOURCE_FILES, messagesOf, overwriteQuestion, safePath, SKIPPED_GLOB, suggestedName } from "./conversion";
import { VIEW_TYPE } from "./diagramEditor";
import { activeCsdText, failureHandler } from "./commandSupport";

export interface ConversionEngine {
  create(params: CreateParams): Promise<CreateResult>;
  addTypes(params: ConvertParams): Promise<ConvertResult>;
  update(params: ConvertParams): Promise<ConvertResult>;
  skeleton(params: SkeletonParams): Promise<SkeletonResult>;
}

export function registerConversionCommands(engine: ConversionEngine, activeDiagram: () => vscode.Uri | undefined, log: (line: string) => void): vscode.Disposable[] {
  const fail = (what: string) => failureHandler(what, log);

  return [
    // Explorer passes (clicked item, selection); tests pass a third argument, the file to write (no save dialog).
    vscode.commands.registerCommand("csd.createCsd", (uri?: vscode.Uri, uris?: vscode.Uri[], saveAs?: vscode.Uri) =>
      createCsd(engine, selection(uri, uris), saveAs).catch(fail("Create .csd")),
    ),
    vscode.commands.registerCommand("csd.addToDiagram", (uri?: vscode.Uri, uris?: vscode.Uri[]) =>
      addToDiagram(engine, selection(uri, uris), activeDiagram()).catch(fail("Add to Diagram")),
    ),
    // T-0112: from the canvas's *Add Referenced Type…* (not in the Command Palette).
    vscode.commands.registerCommand("csd.pullIn", (uri?: vscode.Uri, names?: string[]) =>
      uri === undefined || names === undefined ? undefined : pullIn(engine, uri, names).catch(fail("Add Referenced Type")),
    ),
    // T-0117. Tests pass a second argument, the folder to write to (no folder dialog), and a third, true to overwrite without
    // asking; the Explorer passes its selection (an array) there, which is ignored.
    vscode.commands.registerCommand("csd.generateSkeleton", (uri?: unknown, folder?: unknown, overwrite?: unknown) =>
      generateSkeleton(
        engine,
        (uri instanceof vscode.Uri ? uri : undefined) ?? activeDiagram() ?? activeCsdText(),
        folder instanceof vscode.Uri ? folder : undefined,
        overwrite === true,
      ).catch(fail("Generate C# Skeleton")),
    ),
    vscode.commands.registerCommand("csd.updateFromCode", (uri?: vscode.Uri) =>
      updateFromCode(engine, uri ?? activeDiagram() ?? activeCsdText()).catch(fail("Update from Code")),
    ),
  ];
}

function selection(uri: vscode.Uri | undefined, uris: vscode.Uri[] | undefined): vscode.Uri[] {
  if (uris !== undefined && uris.length > 0) {
    // The clicked item first: it names the new file and its folder.
    return uri === undefined ? uris : [uri, ...uris.filter((u) => u.toString() !== uri.toString())];
  }

  if (uri !== undefined) {
    return [uri];
  }

  const editor = vscode.window.activeTextEditor;
  return editor !== undefined && editor.document.uri.path.toLowerCase().endsWith(".cs") ? [editor.document.uri] : [];
}

async function createCsd(engine: ConversionEngine, items: vscode.Uri[], saveAs: vscode.Uri | undefined): Promise<void> {
  if (items.length === 0) {
    const picked = await vscode.window.showOpenDialog({ canSelectFiles: true, canSelectFolders: true, canSelectMany: true, filters: { "C#": ["cs"] }, title: "Create .csd from" });
    if (picked === undefined || picked.length === 0) {
      return;
    }

    items = picked;
  }

  const first = items[0]!;
  const isFolder = (await vscode.workspace.fs.stat(first)).type === vscode.FileType.Directory;
  const sources = await readSources(items);
  if (sources === undefined) {
    return;
  }

  const result = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: "CSD: creating the diagram…" }, () =>
    engine.create({ sources }),
  );
  const target =
    saveAs ??
    (await vscode.window.showSaveDialog({
      defaultUri: vscode.Uri.joinPath(first, "..", suggestedName(basename(first), isFolder)),
      filters: { "CSD diagram": ["csd"] },
      title: "Save the new diagram",
    }));
  if (target === undefined) {
    return;
  }

  await vscode.workspace.fs.writeFile(target, new TextEncoder().encode(result.text));
  await vscode.commands.executeCommand("vscode.openWith", target, VIEW_TYPE);
  show(result.diagnostics);
}

async function addToDiagram(engine: ConversionEngine, items: vscode.Uri[], active: vscode.Uri | undefined): Promise<void> {
  if (items.length === 0) {
    return;
  }

  const target = chooseTarget(active, openDiagrams());
  let uri: vscode.Uri | undefined;
  if (target.kind === "none") {
    void vscode.window.showInformationMessage("CSD: open a diagram (.csd) first, then use Add to Diagram.");
    return;
  } else if (target.kind === "pick") {
    const picked = await vscode.window.showQuickPick(
      target.uris.map((u) => ({ label: basename(u), description: vscode.workspace.asRelativePath(u), uri: u })),
      { title: "Add to which diagram?" },
    );
    uri = picked?.uri;
  } else {
    uri = target.uri;
  }

  if (uri === undefined) {
    return;
  }

  const sources = await readSources(items);
  if (sources !== undefined) {
    await convert(uri, sources, (params) => engine.addTypes(params));
  }
}

/** T-0112: the named types declared in the workspace, picked by the user, added to the diagram (one undo step). */
async function pullIn(engine: ConversionEngine, uri: vscode.Uri, names: readonly string[]): Promise<void> {
  const folder = vscode.workspace.getWorkspaceFolder(uri)?.uri ?? vscode.Uri.joinPath(uri, "..");
  const sources = await readSources([folder]);
  if (sources === undefined) {
    return;
  }

  const found = declarationsOf(names, sources);
  if (found.length === 0) {
    void vscode.window.showInformationMessage(`CSD: no declaration of ${names.join(", ")} found in the workspace's C# files.`);
    return;
  }

  const once = (name: string) => found.filter((d) => d.name === name).length === 1;
  const picked = await vscode.window.showQuickPick(
    // A name declared in several files (partial parts, or different types) is shown per file; any of them adds the type.
    found.map((d) => ({ label: d.name, description: d.path, picked: once(d.name), declaration: d })),
    { title: "Add which types to the diagram?", canPickMany: true },
  );
  if (picked === undefined || picked.length === 0) {
    return;
  }

  // All sources: a partial type's other parts (and the usings) live in other files; `types` picks what is added.
  const types = [...new Set(picked.map((p) => p.declaration.name))];
  await convert(uri, sources, (params) => engine.addTypes({ ...params, types }));
}

/** T-0117: one `.cs` per type of the diagram into a folder the user picks (csd-syntax 6.3, D-199, D-201). */
async function generateSkeleton(engine: ConversionEngine, uri: vscode.Uri | undefined, folder: vscode.Uri | undefined, overwrite: boolean): Promise<void> {
  if (uri === undefined) {
    void vscode.window.showInformationMessage("CSD: open a diagram to generate C# from it.");
    return;
  }

  const document = await vscode.workspace.openTextDocument(uri);
  const result = await engine.skeleton({ uri: uri.toString(), text: document.getText() });
  if (result.diagnostics.length > 0) {
    const errors = result.diagnostics.length;
    void vscode.window.showWarningMessage(`CSD: the diagram has ${errors === 1 ? "an error" : `${errors} errors`}; fix ${errors === 1 ? "it" : "them"} first (see Problems).`);
    return;
  }

  if (result.files.length === 0) {
    void vscode.window.showInformationMessage("CSD: the diagram has no types to generate.");
    return;
  }

  const csdFolder = uri.scheme !== "untitled" ? vscode.Uri.joinPath(uri, "..") : vscode.workspace.workspaceFolders?.[0]?.uri;
  const target =
    folder ??
    (await vscode.window.showOpenDialog({ canSelectFolders: true, canSelectFiles: false, ...(csdFolder === undefined ? {} : { defaultUri: csdFolder }), openLabel: "Generate Here", title: "Generate C# Skeleton into" }))?.[0];
  if (target === undefined) {
    return;
  }

  if (result.files.some((f) => !safePath(f.path))) {
    throw new Error("the engine returned a file path outside the folder");
  }

  const files = result.files.map((f) => ({ uri: vscode.Uri.joinPath(target, ...f.path.split("/")), text: f.text }));
  const existing = (await Promise.all(files.map((f) => vscode.workspace.fs.stat(f.uri).then(() => true, () => false)))).filter((e) => e).length;
  if (existing > 0 && !overwrite) {
    const answer = await vscode.window.showWarningMessage(overwriteQuestion(existing, files.length), { modal: true }, "Overwrite");
    if (answer !== "Overwrite") {
      return;
    }
  }

  // One workspace edit (D-201). Not undoable: Explorer Undo covers only its own actions.
  const edit = new vscode.WorkspaceEdit();
  for (const file of files) {
    edit.createFile(file.uri, { overwrite: true, contents: new TextEncoder().encode(file.text) });
  }

  if (!(await vscode.workspace.applyEdit(edit))) {
    throw new Error("VS Code did not write the files (is the folder read-only?)");
  }

  void vscode.window.showInformationMessage(`CSD: generated ${files.length === 1 ? "1 file" : `${files.length} files`} in ${vscode.workspace.asRelativePath(target)}.`);
}

async function updateFromCode(engine: ConversionEngine, uri: vscode.Uri | undefined): Promise<void> {
  if (uri === undefined) {
    void vscode.window.showInformationMessage("CSD: open a diagram (.csd) first, then use Update from Code.");
    return;
  }

  // D-70: the .csd's workspace folder, else its own folder; the engine picks the types (D-71).
  const folder = vscode.workspace.getWorkspaceFolder(uri)?.uri ?? vscode.Uri.joinPath(uri, "..");
  const sources = await readSources([folder]);
  if (sources !== undefined) {
    await convert(uri, sources, (params) => engine.update(params));
  }
}

/** Sends the document and the sources, then applies the edits as one undoable workspace edit. */
async function convert(uri: vscode.Uri, sources: SourceFile[], request: (params: ConvertParams) => Promise<ConvertResult>): Promise<void> {
  const document = await vscode.workspace.openTextDocument(uri);
  const version = document.version;
  const result = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: "CSD: updating the diagram…" }, () =>
    request({ uri: uri.toString(), documentVersion: version, text: document.getText(), sources }),
  );
  if (document.version !== version) {
    void vscode.window.showWarningMessage("CSD: the diagram changed while it was being updated; try again.");
    return;
  }

  if (result.edits.length > 0) {
    const edit = new vscode.WorkspaceEdit();
    edit.set(uri, result.edits.map(toVsCode));
    if (!(await vscode.workspace.applyEdit(edit))) {
      throw new Error("VS Code did not apply the edits (is the file read-only?)");
    }
  }

  show(result.diagnostics);
}

/** The `.cs` files of the items (folders searched, D-70), read from open documents first, then from disk. */
async function readSources(items: vscode.Uri[]): Promise<SourceFile[] | undefined> {
  const found = new Map<string, vscode.Uri>();
  for (const item of items) {
    if ((await vscode.workspace.fs.stat(item)).type === vscode.FileType.Directory) {
      for (const file of await vscode.workspace.findFiles(new vscode.RelativePattern(item, "**/*.cs"), SKIPPED_GLOB, MAX_SOURCE_FILES + 1)) {
        found.set(file.toString(), file);
      }
    } else if (item.path.toLowerCase().endsWith(".cs")) {
      found.set(item.toString(), item);
    }
  }

  const { files, truncated } = limitFiles([...found.values()].sort((a, b) => a.path.localeCompare(b.path)));
  if (truncated) {
    void vscode.window.showWarningMessage(`CSD: more than ${MAX_SOURCE_FILES} C# files; only the first ${MAX_SOURCE_FILES} are read.`);
  }

  if (files.length === 0) {
    void vscode.window.showInformationMessage("CSD: no C# files (.cs) found.");
    return undefined;
  }

  const decoder = new TextDecoder();
  return Promise.all(
    files.map(async (file) => {
      const open = vscode.workspace.textDocuments.find((d) => d.uri.toString() === file.toString());
      const text = open?.getText() ?? decoder.decode(await vscode.workspace.fs.readFile(file));
      return { path: vscode.workspace.asRelativePath(file), text };
    }),
  );
}

/** The `.csd` files open as diagrams, in tab order. */
function openDiagrams(): vscode.Uri[] {
  const uris = new Map<string, vscode.Uri>();
  for (const tab of vscode.window.tabGroups.all.flatMap((g) => g.tabs)) {
    if (tab.input instanceof vscode.TabInputCustom && tab.input.viewType === VIEW_TYPE) {
      uris.set(tab.input.uri.toString(), tab.input.uri);
    }
  }

  return [...uris.values()];
}

function show(diagnostics: readonly Diagnostic[]): void {
  const { warnings, infos } = messagesOf(diagnostics);
  if (warnings.length > 0) {
    void vscode.window.showWarningMessage(`CSD: ${warnings.join(" ")}`);
  }

  if (infos.length > 0) {
    void vscode.window.showInformationMessage(`CSD: ${infos.join(" ")}`);
  }
}

function basename(uri: vscode.Uri): string {
  return uri.path.split("/").filter((s) => s.length > 0).pop() ?? "";
}

function toVsCode(edit: TextEdit): vscode.TextEdit {
  const { start, end } = edit.range;
  return new vscode.TextEdit(new vscode.Range(start.line, start.character, end.line, end.character), edit.newText);
}
