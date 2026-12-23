// Diagram Settings popup (T-0071, D-104): the form's values and the one batch edit they give.
import type { CanvasEdit, DependencySourceKind, DiagramModel, MemberStyle } from "@csd/contract";

/** The six dependency sources in the order the popup lists them, with their labels. */
export const DEPENDENCY_SOURCES: readonly { kind: DependencySourceKind; label: string }[] = [
  { kind: "parameter", label: "Method parameters" },
  { kind: "returnType", label: "Return types" },
  { kind: "constructorParameter", label: "Constructor parameters" },
  { kind: "genericConstraint", label: "Generic constraints" },
  { kind: "baseTypeArgument", label: "Base type arguments" },
  { kind: "eventType", label: "Event types" },
];

export interface SettingsForm {
  title: string;
  memberStyle: MemberStyle;
  templateBoxes: boolean;
  dependencies: DependencySourceKind[];
  /** One pattern per line. */
  include: string;
  exclude: string;
}

/** The form filled from the model. */
export function formOf(model: DiagramModel): SettingsForm {
  return {
    title: model.title ?? "",
    memberStyle: model.settings.memberStyle,
    templateBoxes: model.settings.templateBoxes,
    dependencies: [...model.settings.dependencies],
    include: model.settings.include.join("\n"),
    exclude: model.settings.exclude.join("\n"),
  };
}

/** Non-empty trimmed lines. */
export function patterns(text: string): string[] {
  return text
    .split(/\r?\n/)
    .map((l) => l.trim())
    .filter((l) => l !== "");
}

const sameSet = (a: readonly string[], b: readonly string[]) => a.length === b.length && a.every((x) => b.includes(x));
const sameList = (a: readonly string[], b: readonly string[]) => a.length === b.length && a.every((x, i) => x === b[i]);

/** Only the changed settings, as one batch (one undo step); undefined when nothing changed. */
export function settingsEdit(model: DiagramModel, form: SettingsForm): CanvasEdit | undefined {
  const edits: CanvasEdit[] = [];
  const title = form.title.trim();
  if (title !== (model.title ?? "")) {
    edits.push(title === "" ? { kind: "setTitle" } : { kind: "setTitle", title });
  }

  if (form.memberStyle !== model.settings.memberStyle) {
    edits.push({ kind: "setMemberStyle", style: form.memberStyle });
  }

  if (form.templateBoxes !== model.settings.templateBoxes) {
    edits.push({ kind: "setTemplateBoxes", shown: form.templateBoxes });
  }

  if (!sameSet(form.dependencies, model.settings.dependencies)) {
    const sources = DEPENDENCY_SOURCES.map((s) => s.kind).filter((k) => form.dependencies.includes(k));
    edits.push({ kind: "setDependencies", sources });
  }

  const include = patterns(form.include);
  const exclude = patterns(form.exclude);
  if (!sameList(include, model.settings.include) || !sameList(exclude, model.settings.exclude)) {
    edits.push({ kind: "setScope", include, exclude });
  }

  return edits.length === 0 ? undefined : { kind: "batch", edits };
}
