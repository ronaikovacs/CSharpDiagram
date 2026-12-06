// Zoom and pan: screen = diagram * zoom + offset.
import type { Point, Rect } from "@csd/contract";

export interface Viewport {
  offsetX: number;
  offsetY: number;
  zoom: number;
}

export const MIN_ZOOM = 0.1;
export const MAX_ZOOM = 4;

export const IDENTITY: Viewport = { offsetX: 0, offsetY: 0, zoom: 1 };

export function toDiagram(v: Viewport, screen: Point): Point {
  return { x: (screen.x - v.offsetX) / v.zoom, y: (screen.y - v.offsetY) / v.zoom };
}

export function toScreen(v: Viewport, diagram: Point): Point {
  return { x: diagram.x * v.zoom + v.offsetX, y: diagram.y * v.zoom + v.offsetY };
}

/** Zooms by `factor`, keeping the diagram point under `screen` in place. */
export function zoomAt(v: Viewport, screen: Point, factor: number): Viewport {
  const zoom = Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, v.zoom * factor));
  const anchor = toDiagram(v, screen);
  return { zoom, offsetX: screen.x - anchor.x * zoom, offsetY: screen.y - anchor.y * zoom };
}

export function pan(v: Viewport, dx: number, dy: number): Viewport {
  return { ...v, offsetX: v.offsetX + dx, offsetY: v.offsetY + dy };
}

/** Shows `bounds` centred in a `width` × `height` view with `margin` screen pixels around it; never zooms in beyond 1. */
export function fit(bounds: Rect, width: number, height: number, margin = 20): Viewport {
  if (bounds.width <= 0 || bounds.height <= 0 || width <= 0 || height <= 0) {
    return IDENTITY;
  }

  const zoom = Math.min(1, Math.max(MIN_ZOOM, Math.min((width - 2 * margin) / bounds.width, (height - 2 * margin) / bounds.height)));
  return {
    zoom,
    offsetX: (width - bounds.width * zoom) / 2 - bounds.x * zoom,
    offsetY: (height - bounds.height * zoom) / 2 - bounds.y * zoom,
  };
}

export function transform(v: Viewport): string {
  return `translate(${v.offsetX},${v.offsetY}) scale(${v.zoom})`;
}
