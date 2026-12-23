// createCanvas: the DOM side of the canvas. Everything else (rendering, gestures, menus, messages) is pure.
import type { Box, CanvasEdit, CanvasMessage, DiagramModel, Edge, HostMessage, MemberSpec, MemberSpecKind, NewTypeShape, Point, TextMetrics, ThemeKind } from "@csd/contract";
import { CONNECT_LABELS, associationEdit, baseTypeEdit, connectOptions, defaultMemberName, typeNameOf, type ConnectKind } from "./connect.js";
import { MessageBridge } from "./bridge.js";
import { menuFor, type MenuAction, type MenuEntry, type SubmenuItem, type Swatch } from "./commands.js";
import { GestureController, type HitTarget } from "./gestures.js";
import { deletionFor } from "./deletion.js";
import { measureMetrics } from "./metrics.js";
import { OTHER_KINDS, PALETTE, addTypeEdit, defaultTypeName, kindOf, typeNameProblem, type PaletteKind } from "./palette.js";
import { renderModel, type Provisional } from "./render.js";
import { keepExisting, select } from "./selection.js";
import { DEPENDENCY_SOURCES, formOf, settingsEdit } from "./settingsForm.js";
import { canChoose, DEFAULT_QUALIFIER_TYPE, memberFormProblem, multiplicityAfter, type QualifierRow, MULTIPLICITIES, memberEdit, memberFormOf } from "./memberForm.js";
import { canBeGeneric, CONSTRAINTS, nextTypeParameterName, typeParameterProblem, typeParameterRows, typeParametersEdit } from "./typeParameterForm.js";
import { ACCESSES, ACCESSORS, KIND_LABELS, PRIMITIVES, constructorName, draftOf, formEdit, formKinds, newDraft, optionsFor, preview as previewLine, problemOf, typeChoices, type MemberDraft } from "./memberSpecForm.js";
import { CANVAS_CSS } from "./styles.js";
import { toDom } from "./svg.js";
import { fit, IDENTITY, pan, PanDrag, pansWith, toDiagram, transform, zoomAt, type Viewport } from "./viewport.js";

export interface Canvas {
  receive(message: HostMessage): void;
  dispose(): void;
}

export interface CanvasOptions {
  /** Use these metrics instead of measuring the font (tests, export previews). */
  metrics?: TextMetrics;
  theme?: ThemeKind;
}

const STYLE_ID = "csd-canvas-styles";

/** Room kept above the diagram when fitting it, so the palette bar does not cover it. */
const PALETTE_ROOM = 40;

/** The *Other…* entry of a type picker. */
const OTHER = "\u0000other";

/** A member line or member edge with its spec, by member id. */
function memberOf(model: DiagramModel, id: string): { id: string; spec?: MemberSpec | undefined } | undefined {
  const line = model.boxes.flatMap((b) => b.compartments.flatMap((c) => c.lines)).find((l) => l.id === id);
  return line ?? model.edges.filter((e) => e.member === id).map((e) => ({ id, spec: e.spec }))[0];
}

/** The `+` part of a compartment (`add:attributes`) → the kind a new member gets. */
function presetOf(part: string): MemberSpecKind | undefined {
  switch (part) {
    case "add:attributes":
      return "property";
    case "add:operations":
      return "method";
    case "add:literals":
      return "literal";
    default:
      return undefined;
  }
}

/** Measures the text metrics, sends `ready`, then draws every `model` it receives (diagram-contract 7). */
export function createCanvas(element: HTMLElement, postMessage: (message: CanvasMessage) => void, options: CanvasOptions = {}): Canvas {
  const document = element.ownerDocument;
  if (document.getElementById(STYLE_ID) === null) {
    const style = document.createElement("style");
    style.id = STYLE_ID;
    style.textContent = CANVAS_CSS;
    document.head.appendChild(style);
  }

  const root = document.createElement("div");
  root.className = `csd-root csd-theme-${options.theme ?? "light"}`;
  root.tabIndex = 0;
  const status = document.createElement("div");
  status.className = "csd-status";
  status.hidden = true;
  root.appendChild(status);
  // D-179, D-182: one labelled button per kind; click one, then click the canvas to place the new type.
  const palette = document.createElement("div");
  palette.className = "csd-palette";
  palette.setAttribute("role", "toolbar");
  palette.setAttribute("aria-label", "Add type");
  palette.hidden = true;
  root.appendChild(palette);
  element.appendChild(root);

  const metrics = options.metrics ?? measureMetrics(document);
  const bridge = new MessageBridge(postMessage);
  let viewport: Viewport = IDENTITY;
  let fitted = false;
  let selection = new Set<string>();
  let gesture: GestureController | undefined;
  let dragFeedback: Provisional | undefined;
  let panning: PanDrag | undefined;
  /** A right-button pan moved: swallow the context menu it ends with (Windows sends it on button up). */
  let suppressMenu = false;
  let svg: Element | undefined;
  let menu: HTMLElement | undefined;
  let lastClick = { time: 0, id: "" };
  /** The palette kind waiting for a click on the canvas. */
  let placing: NewTypeShape | undefined;

  const screenPoint = (e: MouseEvent): Point => {
    const r = root.getBoundingClientRect();
    return { x: e.clientX - r.left, y: e.clientY - r.top };
  };
  const diagramPoint = (e: MouseEvent): Point => toDiagram(viewport, screenPoint(e));
  const targetOf = (e: Event): HitTarget | undefined => {
    const hit = (e.target as Element | null)?.closest?.("[data-part]");
    const id = hit?.getAttribute("data-id");
    const part = hit?.getAttribute("data-part");
    return id && part ? { id, part } : undefined;
  };

  function draw(): void {
    const model = bridge.model;
    if (model !== undefined) {
      if (!fitted) {
        viewport = fit(model.bounds, root.clientWidth, root.clientHeight, undefined, PALETTE_ROOM);
        fitted = root.clientWidth > 0;
      }

      const provisional = dragFeedback ?? bridge.provisional;
      const node = renderModel(model, {
        metrics,
        selection,
        greyed: bridge.greyed,
        transform: transform(viewport),
        dragging: dragFeedback !== undefined,
        ...(provisional !== undefined ? { provisional } : {}),
      });
      // Interactive view: the svg fills the element and zoom / pan is the content transform.
      delete node.attrs.viewBox;
      const next = toDom(node, document);
      if (svg === undefined) {
        root.insertBefore(next, status);
      } else {
        svg.replaceWith(next);
      }

      svg = next;
    }

    // Hidden while greyed (a parse error) or before the first model; placing mode ends with it.
    palette.hidden = model === undefined || bridge.greyed;
    if (palette.hidden && placing !== undefined) {
      setPlacing(undefined);
    }

    const message = bridge.status();
    status.hidden = message === undefined;
    status.textContent = message ?? "";
  }

  function closeMenu(): void {
    // Focus inside the closing popup goes back to the canvas, so keys (Delete after adding a type) still reach it.
    const hadFocus = menu?.contains(document.activeElement) === true || flyout?.contains(document.activeElement) === true;
    pendingForm = undefined;
    menu?.remove();
    menu = undefined;
    closeFlyout();
    if (hadFocus) {
      root.focus();
    }
  }

  let flyout: HTMLDivElement | undefined;

  /** Inside the open menu or its colour submenu. */
  function inMenu(target: EventTarget | null): boolean {
    return target instanceof Node && (menu?.contains(target) === true || flyout?.contains(target) === true);
  }

  function closeFlyout(): void {
    flyout?.remove();
    flyout = undefined;
  }

  /** D-99: the colour submenu, a grid of swatches beside its entry (in the root, so the menu's scrolling does not clip it). */
  function showSwatches(swatches: readonly Swatch[], item: HTMLElement): void {
    closeFlyout();
    flyout = document.createElement("div");
    flyout.className = "csd-menu csd-swatches";
    for (const swatch of swatches) {
      const cell = document.createElement("div");
      cell.className = `csd-swatch${swatch.color === undefined ? " csd-swatch-none" : ""}${swatch.checked ? " csd-swatch-checked" : ""}`;
      cell.title = swatch.name;
      if (swatch.color !== undefined) {
        cell.style.background = swatch.color;
      }

      cell.addEventListener("click", () => run(swatch.action));
      flyout.appendChild(cell);
    }

    placeFlyout(flyout, item);
  }

  /** A text submenu beside its entry; the current value is checked. */
  function showSubmenu(items: readonly SubmenuItem[], item: HTMLElement): void {
    closeFlyout();
    flyout = document.createElement("div");
    flyout.className = "csd-menu";
    for (const sub of items) {
      const line = document.createElement("div");
      line.className = `csd-menu-item${sub.checked ? " csd-menu-checked" : ""}`;
      line.textContent = sub.label;
      line.addEventListener("click", () => run(sub.action));
      flyout.appendChild(line);
    }

    placeFlyout(flyout, item);
  }

  function placeFlyout(flyout: HTMLDivElement, item: HTMLElement): void {
    root.appendChild(flyout);
    const r = item.getBoundingClientRect();
    const base = root.getBoundingClientRect();
    const right = r.right - base.left;
    const left = right + flyout.offsetWidth <= root.clientWidth ? right : r.left - base.left - flyout.offsetWidth;
    flyout.style.left = `${Math.max(0, left)}px`;
    flyout.style.top = `${Math.max(0, Math.min(r.top - base.top - 4, root.clientHeight - flyout.offsetHeight))}px`;
  }

  /** Where the last menu opened (screen coordinates); popups started from it open there. */
  let menuAt: Point = { x: 16, y: 16 };

  function run(action: MenuAction): void {
    closeMenu();
    switch (action.kind) {
      case "edit":
        bridge.sendEdit(action.edit);
        break;
      case "message":
        bridge.send(action.message);
        break;
      case "fit":
        if (bridge.model !== undefined) {
          viewport = fit(bridge.model.bounds, root.clientWidth, root.clientHeight, undefined, PALETTE_ROOM);
          draw();
        }

        break;
      case "prompt":
        showPrompt(action.title, action.initial, (text) => bridge.sendEdit(action.edit(text)));
        break;
      case "settings":
        showSettings();
        break;
      case "memberForm":
        showMemberForm(action.box, action.member, action.preset);
        break;
      case "typeParameters":
        showTypeParametersPopup(action.box, menuAt);
        break;
      case "rename":
        showRenamePopup(action.box, menuAt);
        break;
    }
  }

  function showMenu(entries: MenuEntry[], at: Point): void {
    closeMenu();
    menuAt = at;
    if (entries.length === 0) {
      return;
    }

    menu = document.createElement("div");
    menu.className = "csd-menu";
    menu.style.left = `${at.x}px`;
    menu.style.top = `${at.y}px`;
    for (const entry of entries) {
      const item = document.createElement("div");
      if (entry === "separator") {
        item.className = "csd-menu-separator";
      } else if ("items" in entry) {
        item.className = "csd-menu-item csd-menu-submenu";
        item.textContent = entry.label;
        const items = entry.items;
        item.addEventListener("mouseenter", () => showSubmenu(items, item));
        item.addEventListener("click", () => showSubmenu(items, item));
      } else if ("swatches" in entry) {
        item.className = "csd-menu-item csd-menu-submenu";
        item.textContent = entry.label;
        const swatches = entry.swatches;
        item.addEventListener("mouseenter", () => showSwatches(swatches, item));
        item.addEventListener("click", () => showSwatches(swatches, item));
      } else {
        item.className = "csd-menu-item";
        item.textContent = entry.label;
        item.addEventListener("mouseenter", closeFlyout);
        item.addEventListener("click", () => run(entry.action));
      }

      menu.appendChild(item);
    }

    root.appendChild(menu);
    // Keep the menu inside the canvas; it scrolls when the canvas is shorter than the menu.
    menu.style.maxHeight = `${root.clientHeight}px`;
    menu.style.overflowY = "auto";
    menu.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - menu.offsetWidth))}px`;
    menu.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - menu.offsetHeight))}px`;
  }

  /** A small text box instead of window.prompt, which webviews block. */
  function showPrompt(title: string, initial: string, done: (text: string) => void): void {
    closeMenu();
    menu = document.createElement("div");
    menu.className = "csd-menu";
    menu.style.left = "16px";
    menu.style.top = "16px";
    menu.style.padding = "8px";
    const label = document.createElement("div");
    label.textContent = title;
    const input = document.createElement("textarea");
    input.value = initial;
    input.rows = 3;
    input.style.width = "260px";
    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    ok.addEventListener("click", () => {
      const text = input.value;
      closeMenu();
      if (text.trim() !== "") {
        done(text);
      }
    });
    cancel.addEventListener("click", closeMenu);
    input.addEventListener("keydown", (e) => {
      if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) {
        ok.click();
      } else if (e.key === "Escape") {
        closeMenu();
      }
    });
    menu.append(label, input, document.createElement("br"), ok, cancel);
    root.appendChild(menu);
    input.focus();
  }

  /** Diagram Settings (T-0071): OK sends the changed settings as one batch; Cancel and Escape send nothing. */
  function showSettings(): void {
    const model = bridge.model;
    if (model === undefined) {
      return;
    }

    closeMenu();
    const form = formOf(model);
    menu = document.createElement("div");
    menu.className = "csd-menu csd-settings";
    menu.setAttribute("role", "dialog");
    menu.setAttribute("aria-modal", "true");
    menu.setAttribute("aria-labelledby", "csd-settings-heading");
    menu.style.left = "16px";
    menu.style.top = "16px";
    const field = (label: string, control: HTMLElement, hint?: string) => {
      const row = document.createElement("label");
      row.className = "csd-settings-row";
      const caption = document.createElement("span");
      caption.textContent = label;
      row.append(caption, control);
      if (hint !== undefined) {
        const small = document.createElement("small");
        small.textContent = hint;
        row.append(small);
      }

      return row;
    };
    const heading = document.createElement("div");
    heading.className = "csd-settings-heading";
    heading.id = "csd-settings-heading";
    heading.textContent = "Diagram Settings";
    const title = document.createElement("input");
    title.value = form.title;
    const style = document.createElement("select");
    for (const [value, label] of [["uml", "UML (+ Name : string)"], ["cSharp", "C# (+ string Name { get; set; })"]] as const) {
      style.add(new Option(label, value, false, form.memberStyle === value));
    }

    const templates = document.createElement("input");
    templates.type = "checkbox";
    templates.checked = form.templateBoxes;
    const templatesRow = document.createElement("label");
    templatesRow.className = "csd-settings-check";
    templatesRow.append(templates, " Type parameters in a dashed box (UML)");

    const sources = document.createElement("fieldset");
    const legend = document.createElement("legend");
    legend.textContent = "Show dependencies from";
    sources.append(legend);
    const boxes = DEPENDENCY_SOURCES.map((s) => {
      const box = document.createElement("input");
      box.type = "checkbox";
      box.checked = form.dependencies.includes(s.kind);
      const row = document.createElement("label");
      row.className = "csd-settings-check";
      row.append(box, ` ${s.label}`);
      sources.append(row);
      return { kind: s.kind, box };
    });
    if (model.settings.scopedDependencies) {
      const note = document.createElement("small");
      note.textContent = "Some types, methods or parameters set their own dependencies in the code; those stay as they are.";
      sources.append(note);
    }

    const lines = (text: string) => {
      const area = document.createElement("textarea");
      area.rows = 2;
      area.value = text;
      return area;
    };
    const include = lines(form.include);
    const exclude = lines(form.exclude);
    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    ok.addEventListener("click", () => {
      const edit = settingsEdit(model, {
        title: title.value,
        memberStyle: style.value === "cSharp" ? "cSharp" : "uml",
        templateBoxes: templates.checked,
        dependencies: boxes.filter((b) => b.box.checked).map((b) => b.kind),
        include: include.value,
        exclude: exclude.value,
      });
      closeMenu();
      if (edit !== undefined) {
        bridge.sendEdit(edit);
      }
    });
    cancel.addEventListener("click", closeMenu);
    menu.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement) && (e.ctrlKey || e.metaKey || !(e.target instanceof HTMLTextAreaElement))) {
        ok.click();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    const scopeHint = "One pattern per line, e.g. Shop.Orders.*; used by the next Update from Code.";
    menu.append(
      heading,
      field("Title", title),
      field("Members", style),
      templatesRow,
      sources,
      field("Include types", include, scopeHint),
      field("Exclude types", exclude),
      buttons,
    );
    root.appendChild(menu);
    menu.style.maxHeight = `${root.clientHeight - 32}px`;
    menu.style.overflowY = "auto";
    title.focus();
  }

  /** T-0077, T-0162: name, qualifiers and multiplicity of a member edge; OK sends the changes (one undo step) and keeps the popup open until the engine answers. */
  function showMemberPopup(edge: Edge, at: Point): void {
    closeMenu();
    const form = memberFormOf(edge);
    menu = document.createElement("div");
    const popup = menu;
    popup.className = "csd-menu csd-settings csd-member-popup csd-with-qualifiers";
    popup.setAttribute("role", "dialog");
    popup.setAttribute("aria-label", "Member");
    const name = document.createElement("input");
    name.value = form.name;
    name.spellcheck = false;
    const nameRow = document.createElement("label");
    nameRow.className = "csd-settings-row";
    const caption = document.createElement("span");
    caption.textContent = "Name";
    nameRow.append(caption, name);
    const multiplicity = document.createElement("fieldset");
    const legend = document.createElement("legend");
    legend.textContent = "Multiplicity";
    multiplicity.append(legend);
    const group = `csd-multiplicity-${Math.random().toString(36).slice(2)}`;
    const radios = MULTIPLICITIES.map((m) => {
      const radio = document.createElement("input");
      radio.type = "radio";
      radio.name = group;
      radio.checked = form.multiplicity === m.value;
      const row = document.createElement("label");
      row.className = "csd-settings-check";
      row.append(radio, ` ${m.label}`);
      multiplicity.append(row);
      return { value: m.value, radio };
    });
    const note = document.createElement("small");
    note.textContent = "A key may have no value, so 1 is not possible.";
    multiplicity.append(note);

    const rows: QualifierRow[] = form.qualifiers.map((q) => ({ ...q }));
    const qualifiers = document.createElement("fieldset");
    const qualifiersLegend = document.createElement("legend");
    qualifiersLegend.textContent = "Qualifiers";
    const list = document.createElement("div");
    const types = document.createElement("datalist");
    types.id = `${group}-types`;
    types.append(...typeChoices(bridge.model?.typeNames).map((t) => new Option(t, t)));
    const add = document.createElement("button");
    add.type = "button";
    add.className = "csd-qualifier-add";
    add.textContent = "+ Add qualifier";
    qualifiers.append(qualifiersLegend, list, add, types);
    qualifiers.disabled = edge.canSetMultiplicity !== true;
    let qualified = rows.length > 0;

    /** Shows the rows; adding the first or removing the last one also changes which multiplicities are possible. */
    function showRows(focus?: number): void {
      list.replaceChildren(...rows.map((q, i) => {
        const row = document.createElement("div");
        row.className = "csd-qualifier-row";
        const input = (key: "name" | "type", label: string, placeholder: string) => {
          const element = document.createElement("input");
          element.value = q[key];
          element.placeholder = placeholder;
          element.spellcheck = false;
          element.setAttribute("aria-label", `${label} of qualifier ${i + 1}`);
          element.addEventListener("input", () => (q[key] = element.value));
          return element;
        };
        const type = input("type", "Type", DEFAULT_QUALIFIER_TYPE);
        type.setAttribute("list", types.id);
        const remove = document.createElement("button");
        remove.type = "button";
        remove.textContent = "×";
        remove.title = "Remove qualifier";
        remove.setAttribute("aria-label", `Remove qualifier ${i + 1}`);
        remove.addEventListener("click", () => {
          rows.splice(i, 1);
          showRows(Math.min(i, rows.length - 1));
        });
        row.append(input("name", "Name", rows.length === 1 ? "key" : `Item${i + 1}`), type, remove);
        return row;
      }));
      const now = rows.length > 0;
      if (now !== qualified) {
        const next = multiplicityAfter(edge, now);
        for (const r of radios) {
          r.radio.checked = r.value === next;
        }
      }

      qualified = now;
      note.hidden = !now;
      for (const r of radios) {
        r.radio.disabled = !canChoose(edge, r.value, now);
      }

      place();
      if (focus !== undefined) {
        (list.querySelectorAll<HTMLInputElement>(".csd-qualifier-row input:first-child")[focus] ?? add).focus();
      }
    }

    /** Keeps the whole popup in view, also when rows are added. */
    function place(): void {
      popup.style.maxHeight = `${root.clientHeight - 16}px`;
      popup.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - popup.offsetWidth))}px`;
      popup.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - popup.offsetHeight))}px`;
    }

    add.addEventListener("click", () => {
      // Empty, not "string": the browser suggests only types that contain the text already there.
      rows.push({ name: "", type: "" });
      showRows(rows.length - 1);
    });
    showRows();
    const error = document.createElement("div");
    error.className = "csd-form-error";
    error.setAttribute("role", "alert");

    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    ok.addEventListener("click", () => {
      if (pendingForm !== undefined) {
        return;
      }

      const values = { name: name.value, multiplicity: radios.find((r) => r.radio.checked)?.value, qualifiers: rows };
      const problem = memberFormProblem(values);
      if (problem !== undefined) {
        error.textContent = problem;
        return;
      }

      const edit = memberEdit(edge, values);
      if (edit === undefined) {
        closeMenu();
        return;
      }

      ok.disabled = true;
      error.textContent = "";
      pendingForm = {
        fail(message: string) {
          pendingForm = undefined;
          ok.disabled = false;
          error.textContent = message;
        },
      };
      bridge.sendEdit(edit);
    });
    cancel.addEventListener("click", closeMenu);
    popup.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement)) {
        ok.click();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    popup.append(nameRow, qualifiers, multiplicity, error, buttons);
    root.appendChild(popup);
    popup.style.overflowY = "auto";
    place();
    name.focus();
    name.select();
  }


  /** The open member form while its edit is on the way: a model closes it, a rejection shows the engine's message in it (T-0087). */
  let pendingForm: { fail(message: string): void } | undefined;

  /** T-0087: *Add Member* / *Edit Member* (D-145–D-147). OK sends one edit and keeps the form open until the engine answers. */
  function showMemberForm(boxId: string, memberId: string | undefined, preset: MemberSpecKind | undefined, at?: Point): void {
    const model = bridge.model;
    const box = model?.boxes.find((b) => b.id === boxId);
    if (model === undefined || box === undefined) {
      return;
    }

    const existing = memberId === undefined ? undefined : memberOf(model, memberId);
    if (memberId !== undefined && existing?.spec === undefined) {
      return;
    }

    closeMenu();
    const draft: MemberDraft = existing?.spec !== undefined ? draftOf(existing.spec, box) : newDraft(box, preset);
    const types = typeChoices(model.typeNames);
    menu = document.createElement("div");
    const form = menu;
    form.className = "csd-menu csd-settings csd-member-form";
    form.setAttribute("role", "dialog");
    form.setAttribute("aria-modal", "true");
    form.setAttribute("aria-labelledby", "csd-member-form-heading");
    const heading = document.createElement("div");
    heading.className = "csd-settings-heading";
    heading.id = "csd-member-form-heading";
    heading.textContent = existing === undefined ? `Add Member to ${box.header.name}` : `Edit ${draft.name}`;

    const row = (label: string, ...controls: HTMLElement[]) => {
      const element = document.createElement("label");
      element.className = "csd-settings-row";
      const caption = document.createElement("span");
      caption.textContent = label;
      element.append(caption, ...controls);
      return element;
    };
    const select = <T extends string>(values: readonly { value: T; label: string }[], current: T, change: (value: T) => void) => {
      const element = document.createElement("select");
      for (const v of values) {
        element.add(new Option(v.label, v.value, false, v.value === current));
      }

      element.addEventListener("change", () => {
        change(element.value as T);
        update();
      });
      return element;
    };
    const check = (label: string, current: boolean, change: (value: boolean) => void) => {
      const box = document.createElement("input");
      box.type = "checkbox";
      box.checked = current;
      box.addEventListener("change", () => {
        change(box.checked);
        update();
      });
      const element = document.createElement("label");
      element.className = "csd-settings-check";
      element.append(box, ` ${label}`);
      return { element, box };
    };
    /** A type picker: the diagram's types, then primitives, then *Other…* with a text box (D-147). */
    const typePicker = (current: string, change: (value: string) => void, allowVoid = false) => {
      const wrap = document.createElement("div");
      wrap.className = "csd-type-picker";
      const list = document.createElement("select");
      const own = types.filter((t) => !PRIMITIVES.includes(t));
      const group = (label: string, names: readonly string[]) => {
        if (names.length === 0) {
          return;
        }

        const element = document.createElement("optgroup");
        element.label = label;
        for (const name of names) {
          element.append(new Option(name, name));
        }

        list.append(element);
      };
      if (allowVoid || current === "void") {
        list.append(new Option("void", "void"));
      }

      group("Diagram", own);
      group("Primitives", PRIMITIVES);
      list.append(new Option("Other…", OTHER));
      const other = document.createElement("input");
      other.spellcheck = false;
      other.placeholder = "C# type, e.g. Dictionary<string, int>";
      const known = current === "void" || types.includes(current);
      list.value = known ? current : OTHER;
      other.value = known ? "" : current;
      other.hidden = known;
      list.addEventListener("change", () => {
        other.hidden = list.value !== OTHER;
        change(list.value === OTHER ? other.value : list.value);
        if (!other.hidden) {
          other.focus();
        }

        update();
      });
      other.addEventListener("input", () => {
        change(other.value);
        update();
      });
      wrap.append(list, other);
      return wrap;
    };

    const kindRow = row("Kind", select(formKinds(box, existing?.spec).map((k) => ({ value: k, label: KIND_LABELS[k] })), draft.kind, (k) => {
      if (draft.kind !== "method" && k === "method" && draft.type === "string") {
        draft.type = "void";
      } else if (draft.kind === "method" && k !== "method" && draft.type === "void") {
        draft.type = "string";
      }

      draft.kind = k;
      rebuild();
    }));
    const name = document.createElement("input");
    name.value = draft.name;
    name.spellcheck = false;
    name.addEventListener("input", () => {
      draft.name = name.value;
      update();
    });
    const body = document.createElement("div");
    const preview = document.createElement("code");
    preview.className = "csd-member-preview";
    const error = document.createElement("div");
    error.className = "csd-form-error";
    error.setAttribute("role", "alert");
    const ok = document.createElement("button");
    ok.textContent = existing === undefined ? "Add" : "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);

    /** The rows that depend on the kind. */
    function rebuild(): void {
      const options = optionsFor(box!, draft.kind);
      // D-184: a constructor's name is the type's, shown but not editable.
      name.disabled = !options.name;
      name.value = options.name ? draft.name : constructorName(box!);
      body.replaceChildren();
      if (options.access) {
        body.append(row("Access", select(ACCESSES.map((a) => ({ value: a, label: a })), draft.access, (a) => (draft.access = a))));
      }

      if (options.type) {
        body.append(row(draft.kind === "method" ? "Returns" : "Type", typePicker(draft.type, (t) => (draft.type = t), draft.kind === "method")));
      }

      if (options.multiplicity) {
        body.append(row("Multiplicity", select(MULTIPLICITIES, draft.multiplicity, (m) => (draft.multiplicity = m))));
      }

      if (options.accessors) {
        body.append(row("Accessors", select(ACCESSORS, draft.accessors, (a) => (draft.accessors = a))));
      }

      if (options.modifiers.length > 0) {
        body.append(row("Modifier", select(options.modifiers.map((m) => ({ value: m, label: m })), options.modifiers.includes(draft.modifier) ? draft.modifier : "none", (m) => (draft.modifier = m))));
      }

      const flags = document.createElement("div");
      flags.className = "csd-member-flags";
      if (options.isStatic) {
        const s = check("static", draft.isStatic || options.staticLocked, (v) => (draft.isStatic = v));
        s.box.disabled = options.staticLocked;
        flags.append(s.element);
      }

      if (options.isReadonly) {
        flags.append(check("readonly", draft.isReadonly, (v) => (draft.isReadonly = v)).element);
      }

      if (flags.childElementCount > 0) {
        body.append(flags);
      }

      if (options.parameters) {
        const fieldset = document.createElement("fieldset");
        const legend = document.createElement("legend");
        legend.textContent = "Parameters";
        fieldset.append(legend);
        draft.parameters.forEach((p, i) => {
          const line = document.createElement("div");
          line.className = "csd-parameter";
          const pName = document.createElement("input");
          pName.value = p.name;
          pName.placeholder = "name";
          pName.spellcheck = false;
          pName.addEventListener("input", () => {
            p.name = pName.value;
            update();
          });
          const remove = document.createElement("button");
          remove.textContent = "×";
          remove.title = "Remove parameter";
          remove.addEventListener("click", () => {
            draft.parameters.splice(i, 1);
            rebuild();
            body.querySelector<HTMLButtonElement>(".csd-add-parameter")?.focus();
          });
          line.append(typePicker(p.type, (t) => (p.type = t)), pName, remove);
          fieldset.append(line);
        });
        const add = document.createElement("button");
        add.textContent = "Add parameter";
        add.className = "csd-add-parameter";
        add.addEventListener("click", () => {
          draft.parameters.push({ name: `p${draft.parameters.length + 1}`, type: "string" });
          rebuild();
          // The rebuild removed the focused button; keep focus in the form so Enter and Escape still work.
          const names = body.querySelectorAll<HTMLInputElement>(".csd-parameter > input");
          names[names.length - 1]?.focus();
          names[names.length - 1]?.select();
        });
        fieldset.append(add);
        body.append(fieldset);
      }

      update();
    }

    function update(): void {
      preview.textContent = previewLine(draft, box!, existing?.spec);
      if (pendingForm === undefined) {
        error.textContent = "";
      }
    }

    const submit = () => {
      if (pendingForm !== undefined) {
        return;
      }

      const problem = problemOf(draft, box);
      if (problem !== undefined) {
        error.textContent = problem;
        return;
      }

      const edit = formEdit(draft, box, existing === undefined ? undefined : { id: existing.id, spec: existing.spec });
      if (edit === undefined) {
        closeMenu();
        return;
      }

      ok.disabled = true;
      error.textContent = "";
      pendingForm = {
        fail(message: string) {
          pendingForm = undefined;
          ok.disabled = false;
          error.textContent = message;
        },
      };
      bridge.sendEdit(edit);
    };
    ok.addEventListener("click", submit);
    cancel.addEventListener("click", closeMenu);
    form.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement) && !(e.target instanceof HTMLSelectElement)) {
        e.preventDefault();
        submit();
      }
    });

    form.append(heading, kindRow, row("Name", name), body, preview, error, buttons);
    rebuild();
    root.appendChild(form);
    // The form grows (parameters, Other… boxes, errors) and the view can shrink: keep it inside the view on every size change,
    // scrolling when it is taller than the view (the buttons stay pinned at the bottom).
    const place = () => {
      if (!form.isConnected) {
        fit.disconnect();
        return;
      }

      form.style.maxHeight = `${Math.max(0, root.clientHeight - 16)}px`;
      form.style.left = `${Math.max(0, Math.min(at?.x ?? 16, root.clientWidth - form.offsetWidth))}px`;
      form.style.top = `${Math.max(0, Math.min(at?.y ?? 16, root.clientHeight - form.offsetHeight))}px`;
    };
    const fit = new ResizeObserver(place);
    form.style.overflowY = "auto";
    place();
    fit.observe(form);
    fit.observe(root);
    // A constructor's name is read-only: focus the first control that can change, so Enter and Escape reach the form.
    if (name.disabled) {
      (body.querySelector<HTMLElement>("select, input, button") ?? form.querySelector<HTMLElement>("select"))?.focus();
    } else {
      name.focus();
      name.select();
    }
  }


  /** T-0088 (D-150): a small picture of the line ending for each kind, drawn with the theme's text colour. */
  function endingPicture(kind: ConnectKind): SVGSVGElement {
    const ns = "http://www.w3.org/2000/svg";
    const svg = document.createElementNS(ns, "svg");
    svg.setAttribute("width", "48");
    svg.setAttribute("height", "16");
    svg.setAttribute("viewBox", "0 0 48 16");
    svg.setAttribute("aria-hidden", "true");
    const path = (d: string, cls?: string, dashed = false) => {
      const p = document.createElementNS(ns, "path");
      p.setAttribute("d", d);
      if (cls !== undefined) {
        p.setAttribute("class", cls);
      }

      if (dashed) {
        p.setAttribute("stroke-dasharray", "4 3");
      }

      svg.append(p);
    };
    switch (kind) {
      case "association":
        path("M4 8H44");
        path("M36 3L44 8L36 13");
        break;
      case "aggregation":
        path("M4 8L12 3L20 8L12 13Z");
        path("M20 8H44");
        break;
      case "composition":
        path("M4 8L12 3L20 8L12 13Z", "csd-filled-shape");
        path("M20 8H44");
        break;
      case "generalization":
        path("M4 8H32");
        path("M32 2L44 8L32 14Z");
        break;
      case "realization":
        path("M4 8H32", undefined, true);
        path("M32 2L44 8L32 14Z");
        break;
    }

    return svg;
  }

  /** T-0088: the drop menu: one picture per valid kind (D-150); association kinds ask for the name first (D-151). */
  function showConnectMenu(sourceId: string, targetId: string, at: Point): void {
    const model = bridge.model;
    const source = model?.boxes.find((b) => b.id === sourceId);
    const target = model?.boxes.find((b) => b.id === targetId);
    if (model === undefined || source === undefined || target === undefined) {
      return;
    }

    const kinds = connectOptions(model, source, target);
    if (kinds.length === 0) {
      return;
    }

    closeMenu();
    menu = document.createElement("div");
    const element = menu;
    element.className = "csd-menu csd-connect-menu";
    element.setAttribute("role", "menu");
    element.setAttribute("aria-label", `Connect ${typeNameOf(source)} to ${typeNameOf(target)}`);
    for (const kind of kinds) {
      const button = document.createElement("button");
      button.setAttribute("role", "menuitem");
      button.title = CONNECT_LABELS[kind];
      button.setAttribute("aria-label", CONNECT_LABELS[kind]);
      button.append(endingPicture(kind));
      button.addEventListener("click", () => {
        if (kind === "generalization" || kind === "realization") {
          closeMenu();
          bridge.sendEdit(baseTypeEdit(source, target));
        } else {
          showAssociationPopup(source, target, kind, at);
        }
      });
      element.append(button);
    }

    element.addEventListener("keydown", (e) => {
      const buttons = Array.from(element.querySelectorAll("button"));
      const index = buttons.indexOf(document.activeElement as HTMLButtonElement);
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "ArrowRight" || e.key === "ArrowLeft") {
        buttons[(index + (e.key === "ArrowRight" ? 1 : buttons.length - 1)) % buttons.length]?.focus();
        e.preventDefault();
      }
    });
    root.appendChild(element);
    element.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - element.offsetWidth))}px`;
    element.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - element.offsetHeight))}px`;
    element.querySelector("button")?.focus();
  }

  /** D-151: name and multiplicity before anything is written; OK sends one `addMember` and waits like the member form. */
  function showAssociationPopup(source: Box, target: Box, kind: "association" | "aggregation" | "composition", at: Point): void {
    const model = bridge.model;
    if (model === undefined) {
      return;
    }

    closeMenu();
    menu = document.createElement("div");
    const popup = menu;
    popup.className = "csd-menu csd-settings csd-member-popup";
    popup.setAttribute("role", "dialog");
    popup.setAttribute("aria-label", `${CONNECT_LABELS[kind]} to ${typeNameOf(target)}`);
    const heading = document.createElement("div");
    heading.className = "csd-settings-heading";
    heading.append(endingPicture(kind), ` ${typeNameOf(source)} → ${typeNameOf(target)}`);
    const name = document.createElement("input");
    name.value = defaultMemberName(model, source, target);
    name.spellcheck = false;
    const nameRow = document.createElement("label");
    nameRow.className = "csd-settings-row";
    const caption = document.createElement("span");
    caption.textContent = "Name";
    nameRow.append(caption, name);
    const multiplicity = document.createElement("fieldset");
    const legend = document.createElement("legend");
    legend.textContent = "Multiplicity";
    multiplicity.append(legend);
    const group = `csd-multiplicity-${Math.random().toString(36).slice(2)}`;
    const radios = MULTIPLICITIES.map((m) => {
      const radio = document.createElement("input");
      radio.type = "radio";
      radio.name = group;
      radio.checked = m.value === (kind === "association" ? "one" : "many");
      const row = document.createElement("label");
      row.className = "csd-settings-check";
      row.append(radio, ` ${m.label}`);
      multiplicity.append(row);
      return { value: m.value, radio };
    });
    const error = document.createElement("div");
    error.className = "csd-form-error";
    error.setAttribute("role", "alert");
    const ok = document.createElement("button");
    ok.textContent = "Add";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    const submit = () => {
      if (pendingForm !== undefined) {
        return;
      }

      if (!/^[A-Za-z_][A-Za-z0-9_]*$/.test(name.value.trim())) {
        error.textContent = name.value.trim() === "" ? "Enter a name." : `'${name.value.trim()}' is not a valid name.`;
        return;
      }

      ok.disabled = true;
      error.textContent = "";
      pendingForm = {
        fail(message: string) {
          pendingForm = undefined;
          ok.disabled = false;
          error.textContent = message;
        },
      };
      bridge.sendEdit(associationEdit(source, target, kind, name.value, radios.find((r) => r.radio.checked)?.value ?? "one"));
    };
    ok.addEventListener("click", submit);
    cancel.addEventListener("click", closeMenu);
    popup.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement)) {
        e.preventDefault();
        submit();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    popup.append(heading, nameRow, multiplicity, error, buttons);
    root.appendChild(popup);
    popup.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - popup.offsetWidth))}px`;
    popup.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - popup.offsetHeight))}px`;
    name.focus();
    name.select();
  }

  function setPlacing(shape: NewTypeShape | undefined): void {
    placing = shape;
    root.classList.toggle("csd-placing", shape !== undefined);
    const other = OTHER_KINDS.some((k) => k.shape === shape);
    for (const button of Array.from(palette.querySelectorAll("button"))) {
      button.setAttribute("aria-pressed", String(button.dataset.shape === "other" ? other : button.dataset.shape === shape));
    }
  }

  /** D-182: the kinds without a button of their own, in a list under *+ Other*; picking one starts placing mode. */
  function showOtherKinds(button: HTMLButtonElement): void {
    closeMenu();
    menu = document.createElement("div");
    const list = menu;
    list.className = "csd-menu csd-other-kinds";
    list.setAttribute("role", "menu");
    list.setAttribute("aria-label", "Other kinds");
    for (const kind of OTHER_KINDS) {
      const item = document.createElement("button");
      item.className = "csd-menu-item";
      item.setAttribute("role", "menuitem");
      item.textContent = kind.label;
      item.addEventListener("click", () => {
        closeMenu();
        setPlacing(kind.shape);
        root.focus();
      });
      list.append(item);
    }

    list.addEventListener("keydown", (e) => {
      const items = Array.from(list.querySelectorAll("button"));
      const index = items.indexOf(document.activeElement as HTMLButtonElement);
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "ArrowDown" || e.key === "ArrowUp") {
        items[(index + (e.key === "ArrowDown" ? 1 : items.length - 1)) % items.length]?.focus();
        e.preventDefault();
      }
    });
    root.appendChild(list);
    const r = root.getBoundingClientRect();
    const b = button.getBoundingClientRect();
    list.style.left = `${Math.max(0, Math.min(b.left - r.left, root.clientWidth - list.offsetWidth))}px`;
    list.style.top = `${b.bottom - r.top + 2}px`;
    list.querySelector("button")?.focus();
  }

  for (const kind of PALETTE) {
    const button = document.createElement("button");
    button.dataset.shape = kind.shape;
    button.title = `Click, then click the diagram to place a new ${kind.label.toLowerCase()}`;
    button.setAttribute("aria-pressed", "false");
    button.textContent = `+ ${kind.label}`;
    // The active kind's button cancels placing mode; another kind switches to it.
    button.addEventListener("click", () => {
      closeMenu();
      setPlacing(placing === kind.shape ? undefined : kind.shape);
      root.focus();
    });
    palette.append(button);
  }

  {
    const button = document.createElement("button");
    button.dataset.shape = "other";
    button.title = "More kinds: abstract class, static class, struct, record, record struct";
    button.setAttribute("aria-pressed", "false");
    button.setAttribute("aria-haspopup", "menu");
    button.textContent = "+ Other";
    // A second click closes the list, or ends placing mode for a kind picked from it.
    button.addEventListener("click", () => {
      if (menu?.classList.contains("csd-other-kinds") === true) {
        closeMenu();
        root.focus();
      } else if (OTHER_KINDS.some((k) => k.shape === placing)) {
        setPlacing(undefined);
        root.focus();
      } else {
        setPlacing(undefined);
        showOtherKinds(button);
      }
    });
    palette.append(button);
  }

  /** D-179: the new type's name; OK sends `addType` and waits like the member form (the host selects the new box). */
  function showTypeNamePopup(kind: PaletteKind, at: Point, point: Point): void {
    const model = bridge.model;
    if (model === undefined) {
      return;
    }

    showNamePopup(`New ${kind.label}`, defaultTypeName(model, kind.shape), at, (name) => addTypeEdit(kind.shape, name, point));
  }

  /** D-183: *Rename…* and a double-click on the header; the selection follows the box through `renamed`. */
  function showRenamePopup(boxId: string, at: Point): void {
    const box = bridge.model?.boxes.find((b) => b.id === boxId);
    if (box === undefined) {
      return;
    }

    const current = constructorName(box);
    showNamePopup(`Rename ${current}`, current, at, (name) => (name.trim() === current ? undefined : { kind: "renameType", box: box.id, name: name.trim() }));
  }

  /** T-0165: the type parameters with their constraints; OK sends them all as one edit and keeps the popup open until the engine answers. */
  function showTypeParametersPopup(boxId: string, at: Point): void {
    const box = bridge.model?.boxes.find((b) => b.id === boxId);
    if (box === undefined || !canBeGeneric(box)) {
      return;
    }

    closeMenu();
    menu = document.createElement("div");
    const popup = menu;
    popup.className = "csd-menu csd-settings csd-member-popup csd-with-constraints";
    popup.setAttribute("role", "dialog");
    const heading = document.createElement("div");
    heading.className = "csd-settings-heading";
    heading.textContent = `Type parameters of ${constructorName(box)}`;
    popup.setAttribute("aria-label", heading.textContent);
    const rows = typeParameterRows(box);
    const list = document.createElement("div");
    const suggestions = document.createElement("datalist");
    suggestions.id = `csd-constraints-${Math.random().toString(36).slice(2)}`;
    suggestions.append(...CONSTRAINTS.map((c) => new Option(c, c)));
    const add = document.createElement("button");
    add.type = "button";
    add.className = "csd-qualifier-add";
    add.textContent = "+ Add type parameter";
    const note = document.createElement("small");
    note.textContent = "A new one is filled in as object where the type is used.";
    const error = document.createElement("div");
    error.className = "csd-form-error";
    error.setAttribute("role", "alert");

    function showRows(focus?: number): void {
      list.replaceChildren(...rows.map((r, i) => {
        const row = document.createElement("div");
        row.className = "csd-qualifier-row";
        const input = (key: "name" | "constraints", label: string, placeholder: string) => {
          const element = document.createElement("input");
          element.value = r[key];
          element.placeholder = placeholder;
          element.spellcheck = false;
          element.setAttribute("aria-label", `${label} of type parameter ${i + 1}`);
          element.addEventListener("input", () => (r[key] = element.value));
          return element;
        };
        const constraints = input("constraints", "Constraints", "constraints");
        constraints.setAttribute("list", suggestions.id);
        const remove = document.createElement("button");
        remove.type = "button";
        remove.textContent = "×";
        remove.title = "Remove type parameter";
        remove.setAttribute("aria-label", `Remove type parameter ${i + 1}`);
        remove.addEventListener("click", () => {
          rows.splice(i, 1);
          showRows(Math.min(i, rows.length - 1));
        });
        row.append(input("name", "Name", "T"), constraints, remove);
        return row;
      }));
      note.hidden = rows.every((r) => r.from !== undefined);
      popup.style.maxHeight = `${root.clientHeight - 16}px`;
      popup.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - popup.offsetWidth))}px`;
      popup.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - popup.offsetHeight))}px`;
      if (focus !== undefined) {
        const field = list.querySelectorAll<HTMLInputElement>(".csd-qualifier-row input:first-child")[focus];
        (field ?? add).focus();
        field?.select();
      }
    }

    add.addEventListener("click", () => {
      rows.push({ from: undefined, name: nextTypeParameterName(rows), constraints: "" });
      showRows(rows.length - 1);
    });
    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    const close = () => {
      closeMenu();
      root.focus();
    };
    const submit = () => {
      if (pendingForm !== undefined) {
        return;
      }

      const problem = typeParameterProblem(rows);
      if (problem !== undefined) {
        error.textContent = problem;
        return;
      }

      const change = typeParametersEdit(box, rows);
      if (change === undefined) {
        close();
        return;
      }

      ok.disabled = true;
      error.textContent = "";
      pendingForm = {
        fail(message: string) {
          pendingForm = undefined;
          ok.disabled = false;
          error.textContent = message;
        },
      };
      bridge.sendEdit(change);
    };
    ok.addEventListener("click", submit);
    cancel.addEventListener("click", close);
    popup.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        close();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement)) {
        e.preventDefault();
        submit();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    popup.append(heading, list, add, note, suggestions, error, buttons);
    root.appendChild(popup);
    popup.style.overflowY = "auto";
    showRows(0);
  }

  /** A name popup: OK sends the edit (none: just closes) and stays open until the engine answers; a rejection shows in it. */
  function showNamePopup(title: string, initial: string, at: Point, edit: (name: string) => CanvasEdit | undefined): void {
    closeMenu();
    menu = document.createElement("div");
    const popup = menu;
    popup.className = "csd-menu csd-settings csd-member-popup";
    popup.setAttribute("role", "dialog");
    popup.setAttribute("aria-label", title);
    const heading = document.createElement("div");
    heading.className = "csd-settings-heading";
    heading.textContent = title;
    const name = document.createElement("input");
    name.value = initial;
    name.spellcheck = false;
    const nameRow = document.createElement("label");
    nameRow.className = "csd-settings-row";
    const caption = document.createElement("span");
    caption.textContent = "Name";
    nameRow.append(caption, name);
    const error = document.createElement("div");
    error.className = "csd-form-error";
    error.setAttribute("role", "alert");
    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    const submit = () => {
      if (pendingForm !== undefined) {
        return;
      }

      const problem = typeNameProblem(name.value);
      if (problem !== undefined) {
        error.textContent = problem;
        return;
      }

      const change = edit(name.value);
      if (change === undefined) {
        closeMenu();
        root.focus();
        return;
      }

      ok.disabled = true;
      error.textContent = "";
      pendingForm = {
        fail(message: string) {
          pendingForm = undefined;
          ok.disabled = false;
          error.textContent = message;
        },
      };
      bridge.sendEdit(change);
    };
    ok.addEventListener("click", submit);
    cancel.addEventListener("click", closeMenu);
    popup.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
        root.focus();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement)) {
        e.preventDefault();
        submit();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    popup.append(heading, nameRow, error, buttons);
    root.appendChild(popup);
    popup.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - popup.offsetWidth))}px`;
    popup.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - popup.offsetHeight))}px`;
    name.focus();
    name.select();
  }

  const onPointerDown = (e: PointerEvent) => {
    // Palette buttons close menus in their click handlers (+ Other toggles its list).
    const onPalette = e.target instanceof Node && palette.contains(e.target);
    if (menu !== undefined && !inMenu(e.target) && !onPalette) {
      closeMenu();
    }

    if (inMenu(e.target) || bridge.model === undefined || onPalette) {
      return;
    }

    root.focus();
    const target = targetOf(e);
    suppressMenu = false;
    // D-179: in placing mode a left click anywhere on the canvas, on a box too, places the new type there.
    const kind = kindOf(placing);
    if (kind !== undefined && e.button === 0 && !bridge.greyed) {
      e.preventDefault();
      setPlacing(undefined);
      showTypeNamePopup(kind, screenPoint(e), diagramPoint(e));
      return;
    }

    if (pansWith(e.button)) {
      panning = new PanDrag(screenPoint(e));
      root.setPointerCapture(e.pointerId);
      return;
    }

    if (e.button === 0 && target === undefined && bridge.greyed && !e.ctrlKey && !e.shiftKey && !e.metaKey) {
      // Left on empty space clears the selection. Otherwise the gesture does it at the end (a click clears, a rectangle
      // replaces), so Esc during a selection rectangle keeps the old selection (T-0107).
      selection = new Set();
      draw();
      return;
    }

    if (e.button !== 0 || bridge.greyed) {
      return;
    }

    // T-0087, T-0106: the + on a compartment of a box (shown on hover or selection) opens Add Member with that kind.
    // A tap (touch, pen) comes before :hover applies, so on an unselected box the + was not visible yet: select instead.
    if (target?.part.startsWith("add:") === true && (e.pointerType === "mouse" || selection.has(target.id))) {
      e.preventDefault();
      showMemberForm(target.id, undefined, presetOf(target.part), screenPoint(e));
      return;
    }

    const now = Date.now();
    const double = target !== undefined && target.id === lastClick.id && now - lastClick.time < 400;
    // T-0087: double-clicking a member row opens Edit Member.
    if (double && target.part === "member" && memberOf(bridge.model, target.id)?.spec !== undefined) {
      // The browser would focus the canvas after this handler, taking focus away from the form.
      e.preventDefault();
      lastClick = { time: 0, id: "" };
      const owner = bridge.model.boxes.find((b) => target.id.startsWith(`${b.id}::`));
      if (owner !== undefined) {
        showMemberForm(owner.id, target.id, undefined, screenPoint(e));
        return;
      }
    }

    // D-183: double-clicking a box's header renames the type.
    if (double && target.part === "header" && !e.shiftKey && !e.ctrlKey && !e.metaKey) {
      e.preventDefault();
      lastClick = { time: 0, id: "" };
      showRenamePopup(target.id, screenPoint(e));
      return;
    }

    // T-0165: double-clicking the template box edits the type parameters.
    if (double && target.part === "template" && !e.shiftKey && !e.ctrlKey && !e.metaKey) {
      e.preventDefault();
      lastClick = { time: 0, id: "" };
      showTypeParametersPopup(target.id, screenPoint(e));
      return;
    }

    // A third click starts over, so a triple-click is not two double-clicks.
    lastClick = double ? { time: 0, id: "" } : { time: now, id: target?.id ?? "" };
    // T-0107: the selection decides whether a dragged box moves alone or with the rest of the selection.
    gesture = new GestureController(bridge.model, 3 / viewport.zoom, metrics.charWidth, selection);
    const result = gesture.down(target, diagramPoint(e), { alt: e.altKey, shift: e.shiftKey, ctrl: e.ctrlKey || e.metaKey, double });
    if (result.kind === "edit") {
      gesture = undefined;
      bridge.sendEdit(result.edit, result.provisional);
      draw();
      return;
    }

    root.setPointerCapture(e.pointerId);
  };

  const onPointerMove = (e: PointerEvent) => {
    if (panning !== undefined) {
      const d = panning.move(screenPoint(e));
      if (panning.dragged && menu !== undefined) {
        closeMenu(); // macOS and Linux open the menu on button down
      }

      viewport = pan(viewport, d.x, d.y);
      draw();
      return;
    }

    if (gesture?.active) {
      const feedback = gesture.move(diagramPoint(e));
      if (feedback !== undefined || dragFeedback !== undefined) {
        dragFeedback = feedback;
        draw();
      }
    }
  };

  const onPointerCancel = () => {
    panning = undefined;
    gesture?.cancel();
    gesture = undefined;
    dragFeedback = undefined;
    draw();
  };

  const onPointerUp = (e: PointerEvent) => {
    if (panning !== undefined) {
      suppressMenu = panning.dragged;
      panning = undefined;
      return;
    }

    if (gesture === undefined) {
      return;
    }

    const result = gesture.up(diagramPoint(e));
    gesture = undefined;
    dragFeedback = undefined;
    if (result.kind === "click") {
      selection = select(selection, result.target?.id, result.additive);
    } else if (result.kind === "marquee") {
      selection = result.additive ? new Set([...selection, ...result.ids]) : new Set(result.ids);
    } else if (result.kind === "connect") {
      showConnectMenu(result.source, result.target, screenPoint(e));
    } else if (result.kind === "memberPopup") {
      showMemberPopup(result.edge, { x: e.clientX - root.getBoundingClientRect().left, y: e.clientY - root.getBoundingClientRect().top });
    } else if (result.kind === "edit") {
      bridge.sendEdit(result.edit, result.provisional);
    }

    draw();
  };

  const onContextMenu = (e: MouseEvent) => {
    // Inside a popup the webview's own menu (copy, paste) applies; typed values are kept.
    if (inMenu(e.target)) {
      return;
    }

    // The palette bar has no menu; the diagram behind it is not the target.
    if (e.target instanceof Node && palette.contains(e.target)) {
      e.preventDefault();
      return;
    }

    e.preventDefault();
    if (suppressMenu || panning?.dragged) {
      suppressMenu = false;
      return;
    }

    if (bridge.model === undefined || bridge.greyed) {
      return;
    }

    const target = targetOf(e);
    if (target !== undefined && !selection.has(target.id)) {
      selection = new Set([target.id]);
      draw();
    }

    showMenu(menuFor(bridge.model, target, diagramPoint(e), selection), screenPoint(e));
  };

  const onWheel = (e: WheelEvent) => {
    // A popup scrolls itself; the diagram behind it stays put.
    if (inMenu(e.target)) {
      return;
    }

    e.preventDefault();
    if (e.ctrlKey || e.metaKey) {
      viewport = zoomAt(viewport, screenPoint(e), Math.exp(-e.deltaY / 300));
    } else {
      viewport = pan(viewport, -e.deltaX, -e.deltaY);
    }

    draw();
  };

  const onKeyDown = (e: KeyboardEvent) => {
    // Keys typed into the note prompt (or any other field) are not canvas commands.
    const typing = e.target instanceof Element && (inMenu(e.target) || e.target.closest("textarea, input") !== null);
    if (typing) {
      return;
    }

    if (e.key === "Escape") {
      closeMenu();
      setPlacing(undefined);
      gesture?.cancel();
      gesture = undefined;
      dragFeedback = undefined;
      draw();
    } else if ((e.key === "Delete" || e.key === "Backspace") && bridge.model !== undefined && !bridge.greyed) {
      // D-176: everything deletable in the selection, in one batch (one undo step).
      const edit = deletionFor(bridge.model, selection);
      if (edit !== undefined) {
        e.preventDefault();
        bridge.sendEdit(edit);
      }
    } else if (e.key === "0" && (e.ctrlKey || e.metaKey) && bridge.model !== undefined) {
      viewport = fit(bridge.model.bounds, root.clientWidth, root.clientHeight, undefined, PALETTE_ROOM);
      draw();
    }
  };

  const resize = new ResizeObserver(() => {
    if (!fitted) {
      draw();
    }
  });

  root.addEventListener("pointerdown", onPointerDown);
  root.addEventListener("pointermove", onPointerMove);
  root.addEventListener("pointerup", onPointerUp);
  root.addEventListener("pointercancel", onPointerCancel);
  root.addEventListener("contextmenu", onContextMenu);
  root.addEventListener("wheel", onWheel, { passive: false });
  root.addEventListener("keydown", onKeyDown);
  resize.observe(root);

  // After createCanvas returns, so a host that answers `ready` at once already has the Canvas.
  queueMicrotask(() => bridge.send({ type: "ready", metrics }));

  return {
    receive(message: HostMessage): void {
      const changed = bridge.receive(message);
      // T-0087: the member form waits for the engine; the next model means it was applied, a rejection is shown in the form.
      if (pendingForm !== undefined) {
        if (changed.modelChanged) {
          closeMenu();
        } else if (message.type === "editRejected") {
          pendingForm.fail(bridge.rejection ?? "The change could not be applied.");
        }
      }

      if (changed.modelChanged && bridge.model !== undefined) {
        selection = keepExisting(selection, bridge.model);
      }

      if (changed.select !== undefined) {
        selection = new Set(changed.select);
      }

      // D-110: the host sends renames before the new model, so the selection survives keepExisting.
      const renamed = changed.renamed;
      if (renamed !== undefined) {
        selection = new Set([...selection].map((id) => renamed.get(id) ?? id));
      }

      if (changed.theme !== undefined) {
        root.className = `csd-root csd-theme-${changed.theme}`;
      }

      if (changed.redraw) {
        draw();
      }
    },
    dispose(): void {
      resize.disconnect();
      root.remove();
    },
  };
}
