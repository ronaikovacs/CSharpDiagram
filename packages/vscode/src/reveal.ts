// Reveal in Diagram (D-56): which element of the model a text position belongs to. Pure.
import type { DiagramModel, Position, Range } from "@csd/contract";

/** The innermost box or member line whose source range contains `position`, or undefined. */
export function elementAt(model: DiagramModel, position: Position): string | undefined {
  let best: { id: string; range: Range } | undefined;
  const consider = (id: string, range: Range) => {
    if (contains(range, position) && (best === undefined || contains(best.range, range.start) && contains(best.range, range.end))) {
      best = { id, range };
    }
  };

  for (const box of model.boxes) {
    consider(box.id, box.source);
    for (const line of box.compartments.flatMap((c) => c.lines)) {
      consider(line.id, line.source);
    }
  }

  return best?.id;
}

const before = (a: Position, b: Position) => a.line < b.line || (a.line === b.line && a.character <= b.character);

function contains(range: Range, p: Position): boolean {
  return before(range.start, p) && before(p, range.end);
}
