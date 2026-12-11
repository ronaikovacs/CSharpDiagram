import type { Box, DiagramModel } from "@csd/contract";
import { describe, expect, it } from "vitest";
import { deletionFor } from "../src/deletion";
import { abstractFactory, NS } from "./fixture";

const model = abstractFactory();
const del = (...ids: string[]) => deletionFor(model, new Set(ids));

describe("deletionFor (D-176)", () => {
  it("one item gives one edit of its kind", () => {
    expect(del(`${NS}WinButton`)).toEqual({ kind: "deleteType", box: `${NS}WinButton` });
    expect(del(`realization:${NS}WinButton->IButton`)).toEqual({ kind: "removeBaseType", edge: `realization:${NS}WinButton->IButton` });
    expect(del(`${NS}WinButton::Paint()`)).toEqual({ kind: "deleteMember", member: `${NS}WinButton::Paint()` });
    expect(del(`aggregation:${NS}Application::_button`)).toEqual({ kind: "deleteMember", member: `${NS}Application::_button` });
    expect(del("note:file#0")).toEqual({ kind: "deleteNote", note: "note:file#0" });
  });

  it("a mixed selection is one batch: notes, members, bases, then types", () => {
    expect(del(`${NS}MacButton`, `realization:${NS}WinFactory->IGuiFactory`, "note:file#0", `${NS}WinButton::Paint()`)).toEqual({
      kind: "batch",
      edits: [
        { kind: "deleteNote", note: "note:file#0" },
        { kind: "deleteMember", member: `${NS}WinButton::Paint()` },
        { kind: "removeBaseType", edge: `realization:${NS}WinFactory->IGuiFactory` },
        { kind: "deleteType", box: `${NS}MacButton` },
      ],
    });
  });

  it("items that go with a deleted box are skipped", () => {
    const edit = del(
      `${NS}IGuiFactory`,
      `note:${NS}IGuiFactory#0`,
      `${NS}IGuiFactory::CreateButton()`,
      `realization:${NS}WinFactory->IGuiFactory`,
      `${NS}Application`,
      `aggregation:${NS}Application::_button`,
      `note:${NS}Application#0`,
    );
    expect(edit).toEqual({ kind: "batch", edits: [{ kind: "deleteType", box: `${NS}IGuiFactory` }, { kind: "deleteType", box: `${NS}Application` }] });
  });

  it("undeletable items are ignored", () => {
    expect(del(`dependency:${NS}IGuiFactory->IButton`)).toBeUndefined();
    expect(del()).toBeUndefined();
    expect(del(`dependency:${NS}IGuiFactory->IButton`, `${NS}AppConfig`)).toEqual({ kind: "deleteType", box: `${NS}AppConfig` });
  });

  it("instance constructors have a spec and can be deleted (D-184)", () => {
    expect(del(`dependency:${NS}IGuiFactory->IButton`, `${NS}Application::Application(IGuiFactory)`)).toEqual({ kind: "deleteMember", member: `${NS}Application::Application(IGuiFactory)` });
  });

  it("a member selected as a line and as an edge is deleted once", () => {
    expect(del(`association:${NS}Application::_factory`, `${NS}Application::_factory`)).toEqual({ kind: "deleteMember", member: `${NS}Application::_factory` });
  });

  it("notes of one owner go last index first, since ids are indices", () => {
    const withNotes: DiagramModel = {
      ...model,
      notes: [0, 1, 2].map((i) => ({ id: `note:file#${i}`, text: "n", bounds: { x: 0, y: 0, width: 10, height: 10 }, owner: "file" })),
    };
    const edit = deletionFor(withNotes, new Set(["note:file#0", "note:file#2", "note:file#1"]));
    expect(edit).toEqual({ kind: "batch", edits: ["note:file#2", "note:file#1", "note:file#0"].map((note) => ({ kind: "deleteNote", note })) });
  });

  it("notes of a deleted member are skipped; notes of several owners each go last index first", () => {
    const member = `${NS}WinButton::Paint()`;
    const note = (id: string, owner: string) => ({ id, text: "n", bounds: { x: 0, y: 0, width: 10, height: 10 }, owner });
    const withNotes: DiagramModel = {
      ...model,
      notes: [note(`note:${member}#0`, member), note("note:file#0", "file"), note("note:file#1", "file"), note(`note:${NS}MacButton#0`, `${NS}MacButton`), note(`note:${NS}MacButton#1`, `${NS}MacButton`)],
    };
    const edit = deletionFor(withNotes, new Set([`note:${member}#0`, member, "note:file#0", `note:${NS}MacButton#0`, "note:file#1", `note:${NS}MacButton#1`]));
    expect(edit).toEqual({
      kind: "batch",
      edits: [
        ...["note:file#1", `note:${NS}MacButton#1`, "note:file#0", `note:${NS}MacButton#0`].map((n) => ({ kind: "deleteNote", note: n })),
        { kind: "deleteMember", member },
      ],
    });
  });

  it("a nested box goes with its container", () => {
    const outer = model.boxes.find((b) => b.id === `${NS}Application`)!;
    const nested: DiagramModel = {
      ...model,
      boxes: [...model.boxes, { ...outer, id: `${NS}Application.Inner`, compartments: [] }],
    };
    expect(deletionFor(nested, new Set([`${NS}Application`, `${NS}Application.Inner`]))).toEqual({ kind: "deleteType", box: `${NS}Application` });
    const operations = outer.compartments.find((c) => c.lines.some((l) => l.spec !== undefined))!;
    const inner: Box = { ...outer, id: `${NS}Application.Inner`, compartments: [{ ...operations, lines: [{ ...operations.lines.find((l) => l.spec !== undefined)!, id: `${NS}Application.Inner::Paint()` }] }] };
    const withMember: DiagramModel = { ...model, boxes: [...model.boxes, inner] };
    expect(deletionFor(withMember, new Set([`${NS}Application`, `${NS}Application.Inner::Paint()`]))).toEqual({ kind: "deleteType", box: `${NS}Application` });
    expect(deletionFor(nested, new Set([`${NS}Application.Inner`]))).toEqual({ kind: "deleteType", box: `${NS}Application.Inner` });
  });
});
