// createCanvas: the DOM side of the canvas. Everything else (rendering, gestures, menus, messages) is pure.
import type { CanvasMessage, Edge, HostMessage, Point, TextMetrics, ThemeKind } from "@csd/contract";
import { MessageBridge } from "./bridge.js";
import { menuFor, type MenuAction, type MenuEntry, type SubmenuItem, type Swatch } from "./commands.js";
import { GestureController, type HitTarget } from "./gestures.js";
import { measureMetrics } from "./metrics.js";
import { renderModel, type Provisional } from "./render.js";
import { keepExisting, select } from "./selection.js";
import { DEPENDENCY_SOURCES, formOf, settingsEdit } from "./settingsForm.js";
import { MULTIPLICITIES, memberEdit, memberFormOf } from "./memberForm.js";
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
        viewport = fit(model.bounds, root.clientWidth, root.clientHeight);
        fitted = root.clientWidth > 0;
      }

      const provisional = dragFeedback ?? bridge.provisional;
      const node = renderModel(model, {
        metrics,
        selection,
        greyed: bridge.greyed,
        transform: transform(viewport),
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

    const message = bridge.status();
    status.hidden = message === undefined;
    status.textContent = message ?? "";
  }

  function closeMenu(): void {
    menu?.remove();
    menu = undefined;
    closeFlyout();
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
          viewport = fit(bridge.model.bounds, root.clientWidth, root.clientHeight);
          draw();
        }

        break;
      case "prompt":
        showPrompt(action.title, action.initial, (text) => bridge.sendEdit(action.edit(text)));
        break;
      case "settings":
        showSettings();
        break;
    }
  }

  function showMenu(entries: MenuEntry[], at: Point): void {
    closeMenu();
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

  /** T-0077: name and multiplicity of a member edge; OK sends the changes (one undo step), Cancel and Escape nothing. */
  function showMemberPopup(edge: Edge, at: Point): void {
    closeMenu();
    const form = memberFormOf(edge);
    menu = document.createElement("div");
    menu.className = "csd-menu csd-settings csd-member-popup";
    menu.setAttribute("role", "dialog");
    menu.setAttribute("aria-label", "Member");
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
      radio.disabled = edge.canSetMultiplicity !== true;
      const row = document.createElement("label");
      row.className = "csd-settings-check";
      row.append(radio, ` ${m.label}`);
      multiplicity.append(row);
      return { value: m.value, radio };
    });
    if (edge.canSetMultiplicity !== true) {
      const note = document.createElement("small");
      note.textContent = "Set by the key of the dictionary.";
      multiplicity.append(note);
    }

    const ok = document.createElement("button");
    ok.textContent = "OK";
    const cancel = document.createElement("button");
    cancel.textContent = "Cancel";
    ok.addEventListener("click", () => {
      const edit = memberEdit(edge, { name: name.value, multiplicity: radios.find((r) => r.radio.checked)?.value });
      closeMenu();
      if (edit !== undefined) {
        bridge.sendEdit(edit);
      }
    });
    cancel.addEventListener("click", closeMenu);
    menu.addEventListener("keydown", (e) => {
      if (e.key === "Escape") {
        closeMenu();
      } else if (e.key === "Enter" && !(e.target instanceof HTMLButtonElement)) {
        ok.click();
      }
    });
    const buttons = document.createElement("div");
    buttons.className = "csd-settings-buttons";
    buttons.append(ok, cancel);
    menu.append(nameRow, multiplicity, buttons);
    root.appendChild(menu);
    menu.style.left = `${Math.max(0, Math.min(at.x, root.clientWidth - menu.offsetWidth))}px`;
    menu.style.top = `${Math.max(0, Math.min(at.y, root.clientHeight - menu.offsetHeight))}px`;
    name.focus();
    name.select();
  }

  const onPointerDown = (e: PointerEvent) => {
    if (menu !== undefined && !inMenu(e.target)) {
      closeMenu();
    }

    if (inMenu(e.target) || bridge.model === undefined) {
      return;
    }

    root.focus();
    const target = targetOf(e);
    suppressMenu = false;
    if (pansWith(e.button)) {
      panning = new PanDrag(screenPoint(e));
      root.setPointerCapture(e.pointerId);
      return;
    }

    if (e.button === 0 && target === undefined && !e.ctrlKey && !e.shiftKey) {
      // Left on empty space only clears the selection for now (a selection rectangle comes later).
      selection = new Set();
      draw();
      return;
    }

    if (e.button !== 0 || bridge.greyed) {
      return;
    }

    const now = Date.now();
    const double = target !== undefined && target.id === lastClick.id && now - lastClick.time < 400;
    // A third click starts over, so a triple-click is not two double-clicks.
    lastClick = double ? { time: 0, id: "" } : { time: now, id: target?.id ?? "" };
    gesture = new GestureController(bridge.model, 3 / viewport.zoom, metrics.charWidth);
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

    showMenu(menuFor(bridge.model, target, diagramPoint(e)), screenPoint(e));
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
      gesture?.cancel();
      gesture = undefined;
      dragFeedback = undefined;
      draw();
    } else if ((e.key === "Delete" || e.key === "Backspace") && bridge.model !== undefined && !bridge.greyed) {
      // Delete removes selected notes; other elements are hidden via the menu, not deleted.
      const notes = bridge.model.notes.filter((n) => selection.has(n.id));
      if (notes.length === 1) {
        bridge.sendEdit({ kind: "deleteNote", note: notes[0]!.id });
      } else if (notes.length > 1) {
        bridge.sendEdit({ kind: "batch", edits: notes.map((n) => ({ kind: "deleteNote", note: n.id })) });
      }
    } else if (e.key === "0" && (e.ctrlKey || e.metaKey) && bridge.model !== undefined) {
      viewport = fit(bridge.model.bounds, root.clientWidth, root.clientHeight);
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
