// A small virtual SVG tree (D-46): the renderer builds it without a DOM, `toDom` mounts it, `toMarkup` serializes it.

export const SVG_NS = "http://www.w3.org/2000/svg";

export type Attributes = Record<string, string | number | undefined>;

export interface SvgNode {
  tag: string;
  attrs: Attributes;
  children: SvgNode[];
  text?: string;
}

/** Creates a node; undefined attributes are left out. */
export function h(tag: string, attrs: Attributes = {}, children: SvgNode[] = [], text?: string): SvgNode {
  return text === undefined ? { tag, attrs, children } : { tag, attrs, children, text };
}

/** Rounds to 3 decimals so markup stays short and stable. */
export function num(value: number): string {
  return String(Math.round(value * 1000) / 1000);
}

/** An SVG path through orthogonal (or any) points: "M x,y L x,y …". */
export function pathData(points: readonly { x: number; y: number }[]): string {
  return points.map((p, i) => `${i === 0 ? "M" : "L"}${num(p.x)},${num(p.y)}`).join(" ");
}

function escape(value: string): string {
  return value.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
}

/** Serializes the tree as SVG markup. */
export function toMarkup(node: SvgNode): string {
  const attrs = Object.entries(node.attrs)
    .filter(([, v]) => v !== undefined)
    .map(([k, v]) => ` ${k}="${escape(String(v))}"`)
    .join("");
  const inner = (node.text === undefined ? "" : escape(node.text)) + node.children.map(toMarkup).join("");
  return inner === "" ? `<${node.tag}${attrs}/>` : `<${node.tag}${attrs}>${inner}</${node.tag}>`;
}

/** Creates DOM elements for the tree. */
export function toDom(node: SvgNode, document: Document): Element {
  const element = document.createElementNS(SVG_NS, node.tag);
  for (const [k, v] of Object.entries(node.attrs)) {
    if (v !== undefined) {
      element.setAttribute(k, String(v));
    }
  }

  if (node.text !== undefined) {
    element.textContent = node.text;
  }

  for (const child of node.children) {
    element.appendChild(toDom(child, document));
  }

  return element;
}

/** Depth-first search, for tests and hit lookups. */
export function findAll(node: SvgNode, predicate: (n: SvgNode) => boolean): SvgNode[] {
  const found: SvgNode[] = predicate(node) ? [node] : [];
  for (const child of node.children) {
    found.push(...findAll(child, predicate));
  }

  return found;
}
