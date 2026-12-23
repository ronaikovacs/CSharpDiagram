// Draws a DiagramModel as a virtual SVG tree (diagram-contract 4; D-46, D-47).
import type { Box, DiagramModel, Edge, EdgeKind, EdgeLabel, Note, Point, Rect, TextMetrics } from "@csd/contract";
import { canConnectFrom } from "./connect.js";
import { kindsOf } from "./memberSpecForm.js";
import { isCorner } from "./routeEditing.js";
import { endSegment, isWhole, visibleParts } from "./sharedLines.js";
import { h, num, pathData, type SvgNode } from "./svg.js";

/** Default text metrics (diagram-contract 8). */
export const DEFAULT_METRICS: TextMetrics = {
  fontFamily: "Consolas, 'Cascadia Mono', monospace",
  fontSize: 11,
  charWidth: 6.05,
  lineHeight: 16,
  padding: 8,
};

/** Geometry drawn instead of the model's while a gesture is in progress (5.3, D-48). */
export interface Provisional {
  boxes?: ReadonlyMap<string, Rect>;
  edges?: ReadonlyMap<string, readonly Point[]>;
  notes?: ReadonlyMap<string, Rect>;
  labels?: ReadonlyMap<string, Point>;
  /** Whole note connectors, when the owner moves too (a box drag carries its notes and their lines). */
  connectors?: ReadonlyMap<string, readonly Point[]>;
  /** T-0088: the line being drawn from a connector handle, and the box under its end. */
  link?: { from: Point; to: Point; over?: string | undefined };
  /** T-0107: the selection rectangle being dragged on the background. */
  marquee?: Rect;
}

export interface RenderView {
  metrics: TextMetrics;
  selection?: ReadonlySet<string>;
  /** The last model, shown greyed out because the text cannot be read (7.1). */
  greyed?: boolean;
  /** Transform of the content group (zoom and pan), e.g. "translate(10,20) scale(1.5)". */
  transform?: string;
  provisional?: Provisional;
  /** A drag is in progress (T-0106: the + icons hide); not set while an edit's result is awaited. */
  dragging?: boolean;
}

/** Margin around the diagram's bounds in the stand-alone view box. */
export const MARGIN = 20;

const DASHED: ReadonlySet<EdgeKind> = new Set<EdgeKind>(["realization", "dependency"]);

/** Marker ids per edge kind: [at the source (marker-start), at the target (marker-end)]. */
const MARKERS: Record<EdgeKind, [string | undefined, string | undefined]> = {
  generalization: [undefined, "csd-triangle"],
  realization: [undefined, "csd-triangle"],
  dependency: [undefined, "csd-arrow"],
  association: [undefined, "csd-arrow"], // D-185
  aggregation: ["csd-diamond", undefined],
  composition: ["csd-diamond-filled", undefined],
  nesting: ["csd-nesting", undefined],
};

/** How far the marker at `end` of an edge of `kind` reaches along the line (0 without a marker). */
export function markerLength(kind: EdgeKind, end: "from" | "to"): number {
  const marker = MARKERS[kind][end === "from" ? 0 : 1];
  return marker === undefined ? 0 : (MARKER_SIZE[marker]?.[0] ?? 0);
}

/** Marker sizes along and across the line, as in `markerDefs` (for the end targets, D-91). */
const MARKER_SIZE: Record<string, [number, number]> = {
  "csd-triangle": [12, 12],
  "csd-arrow": [10, 10],
  "csd-diamond": [16, 10],
  "csd-diamond-filled": [16, 10],
  "csd-nesting": [12, 12],
};

/** The whole drawing: defs, then edges, boxes, notes on top (boxes cover edge ends, notes cover both). */
export function renderModel(model: DiagramModel, view: RenderView): SvgNode {
  const { metrics } = view;
  const selection = view.selection ?? new Set<string>();
  const b = model.bounds;
  const minX = Math.min(0, b.x - MARGIN);
  const minY = Math.min(0, b.y - MARGIN);
  // The view box spans from the top-left margin (or 0) to the bottom-right margin, so both sides keep their margin.
  const width = Math.max(model.canvas?.width ?? 0, b.x + b.width) + MARGIN - minX;
  const height = Math.max(model.canvas?.height ?? 0, b.y + b.height) + MARGIN - minY;
  const boxes = model.boxes.map((box) => withBounds(box, view.provisional?.boxes?.get(box.id), metrics));
  // T-0105: the shared part of lines on the same path is drawn once; selected lines are drawn whole, on top (the unselected
  // line under one then draws the shared part too, hidden by the highlight).
  const edges = edgesInOrder(model.edges, selection);
  const parts = visibleParts(
    edges.map((e) => ({ id: e.id, points: view.provisional?.edges?.get(e.id) ?? e.points, dashed: DASHED.has(e.kind) })),
    new Set(model.edges.filter((e) => selection.has(e.id)).map((e) => e.id)),
  );

  return h(
    "svg",
    {
      xmlns: "http://www.w3.org/2000/svg",
      class: `csd-diagram${view.greyed ? " csd-greyed" : ""}${view.dragging === true ? " csd-dragging" : ""}`,
      viewBox: `${num(minX)} ${num(minY)} ${num(width)} ${num(height)}`,
      "font-family": metrics.fontFamily,
      "font-size": metrics.fontSize,
    },
    [
      ...(model.title === undefined ? [] : [h("title", {}, [], model.title)]),
      markerDefs(),
      h("g", { class: "csd-content", transform: view.transform }, [
        h("g", { class: "csd-edges" }, edges.map((e) => renderEdge(e, selection, view.provisional, parts.get(e.id)))),
        h("g", { class: "csd-boxes" }, boxes.map((box) => renderBox(box, metrics, selection.has(box.id), selection))),
        h("g", { class: "csd-notes" }, model.notes.map((n) => renderNote(n, metrics, selection.has(n.id), view.provisional))),
        // Edge handles on top: a line end lies on a box border, so under the boxes it could not be grabbed.
        // All end targets first, so no edge's invisible targets cover a selected edge's visible handles.
        h("g", { class: "csd-handles" }, [
          ...model.edges.flatMap((e) => endTargets(e, view.provisional)),
          ...model.edges.filter((e) => selection.has(e.id)).flatMap((e) => edgeHandles(e, view.provisional)),
          ...linkFeedback(boxes, view.provisional?.link),
          ...marqueeFeedback(view.provisional?.marquee),
        ]),
      ]),
    ],
  );
}

/** T-0107: the selection rectangle while it is dragged. */
function marqueeFeedback(rect: Rect | undefined): SvgNode[] {
  return rect === undefined ? [] : [h("rect", { x: num(rect.x), y: num(rect.y), width: num(rect.width), height: num(rect.height), class: "csd-marquee" })];
}

/** T-0088: the dashed line from the connector handle, and the box it would connect to. */
function linkFeedback(boxes: readonly Box[], link: Provisional["link"]): SvgNode[] {
  if (link === undefined) {
    return [];
  }

  const over = boxes.find((b) => b.id === link.over)?.bounds;
  return [
    ...(over === undefined ? [] : [h("rect", { x: num(over.x - 3), y: num(over.y - 3), width: num(over.width + 6), height: num(over.height + 6), class: "csd-link-target" })]),
    h("line", { x1: num(link.from.x), y1: num(link.from.y), x2: num(link.to.x), y2: num(link.to.y), class: "csd-link" }),
  ];
}

function markerDefs(): SvgNode {
  const marker = (id: string, viewBox: string, refX: number, refY: number, w: number, hgt: number, shape: SvgNode) =>
    h("marker", { id, viewBox, refX, refY, markerWidth: w, markerHeight: hgt, markerUnits: "userSpaceOnUse", orient: "auto-start-reverse" }, [shape]);
  return h("defs", {}, [
    marker("csd-triangle", "0 0 12 12", 12, 6, 12, 12, h("path", { d: "M0,0 L12,6 L0,12 z", class: "csd-marker-hollow" })),
    marker("csd-arrow", "0 0 10 10", 10, 5, 10, 10, h("path", { d: "M0,0 L10,5 L0,10", class: "csd-marker-open" })),
    marker("csd-diamond", "0 0 16 10", 16, 5, 16, 10, h("path", { d: "M0,5 L8,0 L16,5 L8,10 z", class: "csd-marker-hollow" })),
    marker("csd-diamond-filled", "0 0 16 10", 16, 5, 16, 10, h("path", { d: "M0,5 L8,0 L16,5 L8,10 z", class: "csd-marker-filled" })),
    marker("csd-nesting", "0 0 12 12", 12, 6, 12, 12, h("g", {}, [
      h("circle", { cx: 6, cy: 6, r: 5.5, class: "csd-marker-hollow" }),
      h("path", { d: "M0.5,6 H11.5 M6,0.5 V11.5", class: "csd-marker-open" }),
    ])),
  ]);
}

// --- Boxes -----------------------------------------------------------------------------------

/** Height of the header: down to the first compartment's separator, or the whole box. */
export function headerHeight(box: Box): number {
  const first = box.collapsed ? undefined : box.compartments[0];
  return first?.top ?? box.bounds.height;
}

/** Baseline of a text line whose line box starts at `top`. */
function baseline(top: number, metrics: TextMetrics): number {
  return top + (metrics.lineHeight + metrics.fontSize) / 2 - metrics.fontSize * 0.15;
}

/** The box while it is dragged or resized; its template box stays at the top right corner, right of the middle (as `BoxBuilder.Template`). */
function withBounds(box: Box, bounds: Rect | undefined, metrics: TextMetrics): Box {
  if (bounds === undefined || box.template === undefined) {
    return bounds === undefined ? box : { ...box, bounds };
  }

  const t = box.template.bounds;
  const x = Math.max(bounds.x + bounds.width + metrics.padding - t.width, bounds.x + Math.ceil(bounds.width / 2) + 12);
  return { ...box, bounds, template: { ...box.template, bounds: { ...t, x, y: t.y + bounds.y - box.bounds.y } } };
}

function renderBox(box: Box, metrics: TextMetrics, selected: boolean, selection: ReadonlySet<string>): SvgNode {
  const { x, y, width, height } = box.bounds;
  const header = headerHeight(box);
  const lines: { text: string; cls: string }[] = [];
  if (box.header.stereotype !== undefined) {
    lines.push({ text: `«${box.header.stereotype}»`, cls: "csd-stereotype" });
  }

  const nameClasses = ["csd-name", box.header.italic ? "csd-italic" : "", box.header.underline ? "csd-underline" : ""].filter((c) => c !== "").join(" ");
  lines.push({ text: box.header.name, cls: nameClasses });
  const firstTop = y + (header - lines.length * metrics.lineHeight) / 2;

  const children: SvgNode[] = [
    h("rect", { x: num(x), y: num(y), width: num(width), height: num(height), class: "csd-box-shape", style: box.fill === undefined ? undefined : `fill:${box.fill}`, "data-id": box.id, "data-part": "box" }),
    ...lines.map((line, i) =>
      h("text", { x: num(x + width / 2), y: num(baseline(firstTop + i * metrics.lineHeight, metrics)), "text-anchor": "middle", class: line.cls, "data-id": box.id, "data-part": "header" }, [], line.text),
    ),
  ];

  if (!box.collapsed) {
    for (const compartment of box.compartments) {
      children.push(h("line", { x1: num(x), y1: num(y + compartment.top), x2: num(x + width), y2: num(y + compartment.top), class: "csd-separator" }));
      for (const line of compartment.lines) {
        const cls = ["csd-member", line.italic ? "csd-italic" : "", line.underline ? "csd-underline" : "", selection.has(line.id) ? "csd-selected" : ""].filter((c) => c !== "").join(" ");
        children.push(h("text", { x: num(x + metrics.padding), y: num(y + line.baseline), class: cls, "data-id": line.id, "data-part": "member" }, line.doc === undefined ? [] : [h("title", {}, [], line.doc)], line.text));
      }
    }
  }

  if (box.template !== undefined) {
    const t = box.template.bounds;
    children.push(
      h("rect", { x: num(t.x), y: num(t.y), width: num(t.width), height: num(t.height), class: "csd-template", "data-id": box.id, "data-part": "template" }),
      ...box.template.lines.map((line, i) =>
        h("text", { x: num(t.x + metrics.padding), y: num(baseline(t.y + metrics.padding / 4 + i * metrics.lineHeight, metrics)), class: "csd-template-text", "data-id": box.id, "data-part": "template" }, [], line),
      ),
    );
  }

  if (box.doc !== undefined) {
    children.unshift(h("title", {}, [], box.doc));
  }

  if (canConnectFrom(box)) {
    // T-0088: the connector handle; shown while the box is hovered or selected (CSS), dragging it draws a line.
    const cx = x + width;
    const cy = y + Math.min(header, height) / 2;
    children.push(
      h("g", { class: "csd-connect", "data-id": box.id, "data-part": "connect" }, [
        h("title", {}, [], "Drag to another box to connect"),
        h("circle", { cx: num(cx), cy: num(cy), r: 5, class: "csd-handle-connect", "data-id": box.id, "data-part": "connect" }),
      ]),
    );
  }

  if (kindsOf(box).length > 0) {
    // T-0087: a + on each compartment's separator (and at the bottom when there is none) opens Add Member with that kind.
    // T-0106: drawn on every box; CSS shows them while the box is hovered or selected, like the connector handle.
    const plus = (cx: number, cy: number, part: string, label: string) =>
      h("g", { class: "csd-add-member", "data-id": box.id, "data-part": part }, [
        h("title", {}, [], label),
        h("circle", { cx: num(cx), cy: num(cy), r: 6, class: "csd-handle-add", "data-id": box.id, "data-part": part }),
        h("path", { d: `M${num(cx - 3)} ${num(cy)}H${num(cx + 3)}M${num(cx)} ${num(cy - 3)}V${num(cy + 3)}`, class: "csd-handle-add", "data-id": box.id, "data-part": part }),
      ]);
    const shown = box.collapsed ? [] : box.compartments;
    for (const compartment of shown) {
      children.push(plus(x + width - 12, y + compartment.top, `add:${compartment.kind}`, compartment.kind === "operations" ? "Add method" : compartment.kind === "literals" ? "Add literal" : "Add member"));
    }

    if (shown.length === 0) {
      children.push(plus(x + width / 2, y + height, "add:", "Add member"));
    }
  }

  if (selected) {
    children.push(h("rect", { x: num(x + width - 6), y: num(y + height - 6), width: 8, height: 8, class: "csd-handle csd-resize", "data-id": box.id, "data-part": "resize" }));
  }

  return h("g", { class: `csd-box csd-kind-${box.kind}${box.fill === undefined ? "" : " csd-filled"}${selected ? " csd-selected" : ""}`, "data-id": box.id }, children);
}

// --- Edges -----------------------------------------------------------------------------------

/** Unselected edges in model order, then the selected ones, so a selected line is drawn on top of lines it shares a path with. */
function edgesInOrder(edges: readonly Edge[], selection: ReadonlySet<string>): Edge[] {
  return [...edges.filter((e) => !selection.has(e.id)), ...edges.filter((e) => selection.has(e.id))];
}

/** The first segment from the far edge of the qualifier box on; undefined when the box covers all of it. */
function pastQualifier(points: readonly Point[], box: Rect): [Point, Point] | undefined {
  const first = endSegment(points, false);
  if (first === undefined) {
    return undefined;
  }

  const [from, near] = first;
  // The line may go straight on after the end of a written path (4.2: `routed`).
  const straight = points.slice(points.indexOf(near) + 1);
  let to = near;
  for (const p of straight) {
    const on = (p.x === from.x && Math.sign(p.y - to.y) === Math.sign(to.y - from.y)) || (p.y === from.y && Math.sign(p.x - to.x) === Math.sign(to.x - from.x));
    if (!on) {
      break;
    }

    to = p;
  }

  const [dx, dy] = [to.x - from.x, to.y - from.y];
  const from2 = { x: from.x + Math.sign(dx) * box.width, y: from.y + Math.sign(dy) * box.height };
  return Math.abs(dx) > box.width || Math.abs(dy) > box.height ? [from2, to] : undefined;
}

function renderEdge(edge: Edge, selection: ReadonlySet<string>, provisional: Provisional | undefined, parts: Point[][] | undefined): SvgNode {
  const points = provisional?.edges?.get(edge.id) ?? edge.points;
  const selected = selection.has(edge.id);
  const [marker, end] = MARKERS[edge.kind];
  // A diamond stands beyond the qualifier box, not under it (diagram-contract 4.2).
  const beyond = marker === undefined || edge.qualifier === undefined ? undefined : pastQualifier(points, edge.qualifier.bounds);
  const start = beyond === undefined ? marker : undefined;
  const lineClass = `csd-line${DASHED.has(edge.kind) ? " csd-dashed" : ""}`;
  const children: SvgNode[] = [];
  if (selected || parts === undefined || isWhole(points, parts)) {
    children.push(
      h("path", {
        d: pathData(points),
        class: lineClass,
        "marker-start": start === undefined ? undefined : `url(#${start})`,
        "marker-end": end === undefined ? undefined : `url(#${end})`,
      }),
    );
  } else {
    // T-0105: only the parts no earlier line draws; the end markers sit on stroke-less copies of the end segments.
    if (parts.length > 0) {
      children.push(h("path", { d: parts.map((p) => pathData(p)).join(" "), class: lineClass }));
    }

    const first = endSegment(points, false);
    const last = endSegment(points, true);
    if (start !== undefined && first !== undefined) {
      children.push(h("path", { d: pathData(first), class: "csd-line csd-marker-carrier", "marker-start": `url(#${start})` }));
    }

    if (end !== undefined && last !== undefined) {
      children.push(h("path", { d: pathData(last), class: "csd-line csd-marker-carrier", "marker-end": `url(#${end})` }));
    }
  }

  // Wide transparent strokes per segment are the hit targets (D-47).
  for (let i = 0; i + 1 < points.length; i++) {
    children.push(h("path", { d: pathData([points[i]!, points[i + 1]!]), class: "csd-hit", "data-id": edge.id, "data-part": `segment:${i}` }));
  }

  if (edge.qualifier !== undefined) {
    const { bounds: q, lines } = edge.qualifier;
    const hit = edge.member === undefined ? {} : { "data-id": edge.id, "data-part": "qualifier" };
    children.push(
      h("rect", { x: num(q.x), y: num(q.y), width: num(q.width), height: num(q.height), class: "csd-qualifier", ...hit }),
      ...lines.map((line, i) =>
        h("text", { x: num(q.x + q.width / 2), y: num(q.y + (q.height * (i + 0.5)) / lines.length + 4), "text-anchor": "middle", class: "csd-label", ...hit }, [], line),
      ),
    );
  }

  if (beyond !== undefined) {
    children.push(h("path", { d: pathData(beyond), class: "csd-line csd-marker-carrier", "marker-start": `url(#${marker})` }));
  }

  for (const label of edge.labels) {
    children.push(renderLabel(edge, label, provisional));
  }

  return h("g", { class: `csd-edge csd-edge-${edge.kind}${selected ? " csd-selected" : ""}`, "data-id": edge.id }, children);
}

/**
 * D-91: invisible targets on both ends of every edge, above the boxes, so an end can be dragged at once: a circle on
 * the end point and, where the end has a marker, a band over the whole marker (2 units wider on each side).
 */
function endTargets(edge: Edge, provisional: Provisional | undefined): SvgNode[] {
  const points = provisional?.edges?.get(edge.id) ?? edge.points;
  const [fromMarker, toMarker] = MARKERS[edge.kind];
  const target = (end: Point | undefined, next: Point | undefined, marker: string | undefined, part: string): SvgNode[] => {
    if (end === undefined) {
      return [];
    }

    const nodes = [h("circle", { cx: num(end.x), cy: num(end.y), r: 5, class: "csd-end-hit", "data-id": edge.id, "data-part": part })];
    const size = marker === undefined ? undefined : MARKER_SIZE[marker];
    const length = next === undefined ? 0 : Math.hypot(next.x - end.x, next.y - end.y);
    if (size !== undefined && next !== undefined && length > 0) {
      const tip = { x: end.x + ((next.x - end.x) / length) * size[0], y: end.y + ((next.y - end.y) / length) * size[0] };
      nodes.push(h("path", { d: pathData([end, tip]), "stroke-width": size[1] + 4, class: "csd-end-hit", "data-id": edge.id, "data-part": part }));
    }

    return nodes;
  };

  return [...target(points[0], points[1], fromMarker, "end:from"), ...target(points.at(-1), points.at(-2), toMarker, "end:to")];
}

/** A selected edge's corner and end handles, drawn in the top layer. */
function edgeHandles(edge: Edge, provisional: Provisional | undefined): SvgNode[] {
  const points = provisional?.edges?.get(edge.id) ?? edge.points;
  if (points.length === 0) {
    return [];
  }

  const handles: SvgNode[] = [];
  for (let i = 1; i + 1 < points.length; i++) {
    if (isCorner(points, i)) {
      handles.push(h("circle", { cx: num(points[i]!.x), cy: num(points[i]!.y), r: 3.5, class: "csd-handle", "data-id": edge.id, "data-part": `corner:${i}` }));
    }
  }

  const first = points[0]!;
  const last = points[points.length - 1]!;
  handles.push(
    h("circle", { cx: num(first.x), cy: num(first.y), r: 4, class: "csd-handle csd-end", "data-id": edge.id, "data-part": "end:from" }),
    h("circle", { cx: num(last.x), cy: num(last.y), r: 4, class: "csd-handle csd-end", "data-id": edge.id, "data-part": "end:to" }),
  );
  return handles;
}

function renderLabel(edge: Edge, label: EdgeLabel, provisional: Provisional | undefined): SvgNode {
  const roleName = label.role === "roleName";
  const hit = roleName ? "label" : label.role === "multiplicity" && edge.member !== undefined ? "multiplicity" : undefined;
  const position = (roleName ? provisional?.labels?.get(edge.id) : undefined) ?? label.position;
  return h(
    "text",
    {
      x: num(position.x),
      y: num(position.y),
      "text-anchor": label.anchor,
      class: `csd-label${label.underline ? " csd-underline" : ""}`,
      "data-id": hit === undefined ? undefined : edge.id,
      "data-part": hit,
    },
    [],
    label.text,
  );
}

// --- Notes -----------------------------------------------------------------------------------

const FOLD = 8;

function renderNote(note: Note, metrics: TextMetrics, selected: boolean, provisional: Provisional | undefined): SvgNode {
  const bounds = provisional?.notes?.get(note.id) ?? note.bounds;
  const { x, y, width, height } = bounds;
  const shape = `M${num(x)},${num(y)} H${num(x + width - FOLD)} L${num(x + width)},${num(y + FOLD)} V${num(y + height)} H${num(x)} Z M${num(x + width - FOLD)},${num(y)} V${num(y + FOLD)} H${num(x + width)}`;
  const children: SvgNode[] = [];
  const dx = bounds.x - note.bounds.x;
  const dy = bounds.y - note.bounds.y;
  if (note.connector !== undefined && note.connector.length > 1) {
    // While a note is dragged its connector's note end (the last point, diagram-contract 4.3) moves with it.
    const last = note.connector.length - 1;
    const connector = provisional?.connectors?.get(note.id) ?? note.connector.map((p, i) => (i === last ? { x: p.x + dx, y: p.y + dy } : p));
    children.push(h("path", { d: pathData(connector), class: "csd-note-connector" }));
  }

  children.push(h("path", { d: shape, class: "csd-note-shape", "data-id": note.id, "data-part": "note" }));
  note.text.split("\n").forEach((line, i) => {
    children.push(h("text", { x: num(x + metrics.padding), y: num(baseline(y + metrics.padding / 2 + i * metrics.lineHeight, metrics)), class: "csd-note-text", "data-id": note.id, "data-part": "note" }, [], line));
  });

  return h("g", { class: `csd-note${selected ? " csd-selected" : ""}`, "data-id": note.id }, children);
}
