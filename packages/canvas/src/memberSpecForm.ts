// Add Member / Edit Member form (T-0087, D-145–D-147, D-149): the values, the options a box allows, the preview and the edit.
import type { Access, Box, CanvasEdit, MemberLine, MemberModifier, MemberSpec, MemberSpecKind, Multiplicity, PropertyAccessors } from "@csd/contract";

/** Common primitives offered after the diagram's own types (D-147). */
export const PRIMITIVES: readonly string[] = ["string", "int", "bool", "double", "decimal", "long", "float", "char", "byte", "object", "DateTime", "Guid", "TimeSpan"];

export const KIND_LABELS: Readonly<Record<MemberSpecKind, string>> = { field: "Field", property: "Property", method: "Method", constructor: "Constructor", event: "Event", literal: "Literal" };

export const ACCESSES: readonly Access[] = ["public", "private", "protected", "internal"];

export const ACCESSORS: readonly { value: PropertyAccessors; label: string }[] = [
  { value: "getSet", label: "{ get; set; }" },
  { value: "get", label: "{ get; }" },
  { value: "getInit", label: "{ get; init; }" },
];

export interface ParameterDraft {
  name: string;
  type: string;
}

/** Everything the form shows; `specOf` keeps only what applies to the kind. */
export interface MemberDraft {
  kind: MemberSpecKind;
  name: string;
  access: Access;
  /** For a method, the return type. */
  type: string;
  multiplicity: Multiplicity;
  isStatic: boolean;
  modifier: MemberModifier;
  isReadonly: boolean;
  accessors: PropertyAccessors;
  parameters: ParameterDraft[];
}

/** Which controls the form shows for `box` and the draft's kind (D-146: only valid options). */
export interface FormOptions {
  kinds: MemberSpecKind[];
  /** False for constructors: the name is the type's (D-184). */
  name: boolean;
  /** False in interfaces and enums: no access modifier is written. */
  access: boolean;
  /** False for literals; forced on in a static class (`staticLocked`). */
  isStatic: boolean;
  staticLocked: boolean;
  modifiers: MemberModifier[];
  isReadonly: boolean;
  accessors: boolean;
  type: boolean;
  multiplicity: boolean;
  parameters: boolean;
}

const isInterface = (box: Box) => box.kind === "interface";
const isStaticClass = (box: Box) => box.shape === "staticClass";

/** The kinds `box` allows; the model's list, or what its kind implies. */
export function kindsOf(box: Box): MemberSpecKind[] {
  if (box.memberKinds !== undefined) {
    return box.memberKinds;
  }

  return box.kind === "enum" ? ["literal"] : box.kind === "delegate" ? [] : isInterface(box) ? ["property", "method", "event"] : ["field", "property", "method", "event"];
}

/** The kinds the form offers: an existing member keeps to or away from constructor (the engine cannot change that kind, D-184). */
export function formKinds(box: Box, existing?: MemberSpec): MemberSpecKind[] {
  const kinds = kindsOf(box);
  if (existing === undefined) {
    return kinds;
  }

  return existing.kind === "constructor" ? ["constructor"] : kinds.filter((k) => k !== "constructor");
}

/**
 * The type's own name, also a constructor's: the last part of the box id without its arity (`Ns.Outer`1.Inner` → `Inner`,
 * `Ns.Repo`1` → `Repo`). The header can differ (`+ Order` with type visibility, `Outer.Inner` for a nested type).
 */
export function constructorName(box: Box): string {
  return (box.id.split(".").pop() ?? box.id).replace(/`\d+$/, "");
}

export function optionsFor(box: Box, kind: MemberSpecKind): FormOptions {
  const literal = kind === "literal";
  const constructor = kind === "constructor";
  const modifiers: MemberModifier[] =
    isInterface(box) || literal || constructor || kind === "field" || isStaticClass(box)
      ? []
      : box.kind === "struct" || box.kind === "recordStruct"
        ? ["none", "override"]
        : box.shape === "abstractClass" || (box.kind === "record" && box.header.italic)
          ? ["none", "abstract", "virtual", "override"]
          : ["none", "virtual", "override"];
  return {
    kinds: kindsOf(box),
    name: !constructor,
    access: !isInterface(box) && !literal,
    isStatic: !literal && !constructor,
    staticLocked: isStaticClass(box),
    modifiers,
    isReadonly: kind === "field",
    accessors: kind === "property",
    type: !literal && !constructor,
    multiplicity: kind === "field" || kind === "property",
    parameters: kind === "method" || constructor,
  };
}

/** D-146: a new member is a public property `{ get; set; }` (or the preset kind, or a literal in an enum). */
export function newDraft(box: Box, kind?: MemberSpecKind): MemberDraft {
  const kinds = kindsOf(box);
  const chosen = kind !== undefined && kinds.includes(kind) ? kind : kinds.includes("property") ? "property" : (kinds[0] ?? "property");
  return {
    kind: chosen,
    name: "",
    access: "public",
    type: chosen === "method" ? "void" : "string",
    multiplicity: "one",
    isStatic: isStaticClass(box),
    modifier: "none",
    isReadonly: false,
    accessors: "getSet",
    parameters: [],
  };
}

/** The draft of an existing member (*Edit Member*). */
export function draftOf(spec: MemberSpec, box: Box): MemberDraft {
  return {
    kind: spec.kind,
    name: spec.name,
    access: spec.access === "protectedInternal" || spec.access === "privateProtected" ? "protected" : spec.access,
    type: spec.type ?? (spec.kind === "method" ? "void" : "string"),
    multiplicity: spec.multiplicity ?? "one",
    isStatic: spec.isStatic ?? isStaticClass(box),
    modifier: spec.modifier ?? "none",
    isReadonly: spec.isReadonly ?? false,
    accessors: spec.accessors ?? "getSet",
    parameters: (spec.parameters ?? []).map((p) => ({ ...p })),
  };
}

/** The draft as a `MemberSpec`: only the fields the kind and box use. */
export function specOf(draft: MemberDraft, box: Box, original?: MemberSpec): MemberSpec {
  const options = optionsFor(box, draft.kind);
  // An access the menu can't show (protected internal) stays as it was while "protected" is kept.
  const access = original !== undefined && draft.access === "protected" && (original.access === "protectedInternal" || original.access === "privateProtected") ? original.access : draft.access;
  const spec: MemberSpec = { kind: draft.kind, name: options.name ? draft.name.trim() : constructorName(box), access };
  if (options.type) {
    spec.type = draft.type.trim();
  }

  if (options.multiplicity && draft.multiplicity !== "one") {
    spec.multiplicity = draft.multiplicity;
  }

  if (options.isStatic && (draft.isStatic || options.staticLocked)) {
    spec.isStatic = true;
  }

  // A modifier the form does not offer here stays as it was (it is not shown, so it cannot have been changed).
  const kept = original?.modifier !== undefined && original.modifier !== "none" && !options.modifiers.includes(original.modifier) && original.kind === draft.kind;
  const modifier = kept ? original.modifier : draft.modifier;
  if ((kept || options.modifiers.includes(modifier ?? "none")) && modifier !== undefined && modifier !== "none" && !(spec.isStatic ?? false)) {
    spec.modifier = modifier;
  }

  if (options.isReadonly && draft.isReadonly) {
    spec.isReadonly = true;
  }

  if (options.accessors) {
    spec.accessors = draft.accessors;
  }

  if (options.parameters) {
    spec.parameters = draft.parameters.map((p) => ({ name: p.name.trim(), type: p.type.trim() }));
  }

  return spec;
}

const IDENTIFIER = /^[A-Za-z_][A-Za-z0-9_]*$/;

/** A message for what the form can check itself; the engine checks the rest (types, clashes). */
export function problemOf(draft: MemberDraft, box: Box): string | undefined {
  const options = optionsFor(box, draft.kind);
  const name = draft.name.trim();
  if (options.name && name === "") {
    return "Enter a name.";
  }

  if (options.name && !IDENTIFIER.test(name)) {
    return `'${name}' is not a valid name.`;
  }

  if (options.type && draft.type.trim() === "") {
    return "Choose a type.";
  }

  if (options.parameters) {
    const names = new Set<string>();
    for (const p of draft.parameters) {
      if (!IDENTIFIER.test(p.name.trim())) {
        return p.name.trim() === "" ? "Every parameter needs a name." : `'${p.name.trim()}' is not a valid parameter name.`;
      }

      if (p.type.trim() === "") {
        return `Choose a type for '${p.name.trim()}'.`;
      }

      if (names.has(p.name.trim())) {
        return `Two parameters are called '${p.name.trim()}'.`;
      }

      names.add(p.name.trim());
    }
  }

  return undefined;
}

const COLLECTION = /^(?:[\w.:]+[.:])?(?:List|IList|ICollection|IEnumerable|IReadOnlyList|IReadOnlyCollection|Collection|ObservableCollection|HashSet|ISet|SortedSet|Queue|Stack|LinkedList|ImmutableList|ImmutableArray)<(.+)>$/;

const DICTIONARY = /^(?:[\w.:]+[.:])?(?:I|IReadOnly|Sorted|Concurrent|Frozen|IImmutable|Immutable|ImmutableSorted)?(?:Dictionary|(?<=\bSorted)List|(?<=\bI)Lookup)<.+>\??$/;

/** For a dictionary, only the value type changes: `*` → a collection of values, `0..1` → one value (`ILookup` becomes a `Dictionary`). */
function qualifiedTypeText(type: string, multiplicity: Multiplicity | undefined): string {
  let depth = 0;
  let comma = -1;
  for (let i = 0; i < type.length && comma < 0; i++) {
    const c = type[i]!;
    depth += "<([".includes(c) ? 1 : ">)]".includes(c) ? -1 : 0;
    comma = c === "," && depth === 1 ? i : -1;
  }

  const end = type.lastIndexOf(">");
  if (comma < 0 || multiplicity === undefined || multiplicity === "one") {
    return type;
  }

  const lookup = /^((?:[\w.:]+[.:])?)ILookup</.exec(type);
  const value = type.slice(comma + 1, end).trim();
  const isMany = value.endsWith("]") || COLLECTION.test(value.replace(/\?$/, "")) || DICTIONARY.test(value);
  if (multiplicity === "many") {
    return isMany || lookup !== null ? type : `${type.slice(0, comma)}, ${typeText(value, "many")}${type.slice(end)}`;
  }

  const head = lookup === null ? type.slice(0, comma) : `${lookup[1] === "" ? "" : "global::System.Collections.Generic."}Dictionary${type.slice(lookup[0].length - 1, comma)}`;
  let single = value;
  for (let next = typeText(single, "one"); next !== single; next = typeText(single, "one")) {
    single = next;
  }

  return `${head}, ${single}${type.slice(end)}`;
}

/** The type with the multiplicity, as the engine writes it (`setMultiplicity`): a written collection or array is kept for *, unwrapped for 1 and 0..1. */
export function typeText(type: string, multiplicity: Multiplicity | undefined): string {
  let outer = type.trim();
  if (DICTIONARY.test(outer)) {
    return qualifiedTypeText(outer, multiplicity);
  }

  outer = outer.startsWith("Nullable<") && outer.endsWith(">") ? outer.slice(9, -1) : outer.endsWith("?") ? outer.slice(0, -1) : outer;
  const generic = COLLECTION.exec(outer);
  const element = generic?.[1] ?? (outer.endsWith("[]") && !outer.slice(0, -2).includes("[") ? outer.slice(0, -2) : undefined);
  const single = element ?? outer;
  const plain = single.endsWith("?") ? single.slice(0, -1) : single;
  return multiplicity === "zeroOrOne" ? `${plain}?` : multiplicity === "many" ? (element !== undefined ? outer : `List<${plain}>`) : plain;
}

/** One C# line close to what the engine writes, shown live under the form. */
export function preview(draft: MemberDraft, box: Box, original?: MemberSpec): string {
  const spec = specOf(draft, box, original);
  const name = spec.name === "" ? "Name" : spec.name;
  if (spec.kind === "literal") {
    return name;
  }

  const words: string[] = [];
  if (optionsFor(box, spec.kind).access) {
    words.push(spec.access === "protectedInternal" ? "protected internal" : spec.access === "privateProtected" ? "private protected" : spec.access);
  }

  const parameters = () => (spec.parameters ?? []).map((p) => `${p.type || "?"} ${p.name || "?"}`).join(", ");
  if (spec.kind === "constructor") {
    return `${[...words, name].join(" ")}(${parameters()});`;
  }

  if (spec.isStatic === true) {
    words.push("static");
  }

  if (spec.modifier !== undefined) {
    words.push(spec.modifier);
  }

  if (spec.isReadonly === true) {
    words.push("readonly");
  }

  if (spec.kind === "event") {
    words.push("event");
  }

  const type = spec.type ?? "";
  words.push((type === "" ? "" : spec.kind === "method" || spec.kind === "event" ? type : typeText(type, spec.multiplicity)) || "?", name);
  const head = words.join(" ");
  switch (spec.kind) {
    case "property":
      return `${head} ${ACCESSORS.find((a) => a.value === spec.accessors)?.label ?? "{ get; set; }"}`;
    case "method":
      return `${head}(${parameters()});`;
    default:
      return `${head};`;
  }
}

/** The type names offered by the picker: the diagram's own, then primitives not already listed (D-147). */
export function typeChoices(typeNames: readonly string[] | undefined): string[] {
  const own = [...new Set(typeNames ?? [])].filter((t) => !PRIMITIVES.includes(t)).sort((a, b) => a.localeCompare(b));
  return [...own, ...PRIMITIVES];
}

/** `addMember` for a new member, `editMember` for an existing one; undefined when nothing changed. */
export function formEdit(draft: MemberDraft, box: Box, existing?: MemberLine | { id: string; spec?: MemberSpec | undefined }): CanvasEdit | undefined {
  if (existing === undefined) {
    return { kind: "addMember", box: box.id, member: specOf(draft, box) };
  }

  const spec = specOf(draft, box, existing.spec);
  if (existing.spec !== undefined && sameSpec(spec, existing.spec)) {
    return undefined;
  }

  return { kind: "editMember", member: existing.id, spec };
}

function sameSpec(a: MemberSpec, b: MemberSpec): boolean {
  const norm = (s: MemberSpec) =>
    JSON.stringify({
      kind: s.kind,
      name: s.name,
      access: s.access,
      type: s.type,
      accessors: s.accessors,
      multiplicity: s.multiplicity === "one" ? undefined : s.multiplicity,
      isStatic: s.isStatic === true ? true : undefined,
      modifier: s.modifier === "none" ? undefined : s.modifier,
      isReadonly: s.isReadonly === true ? true : undefined,
      parameters: s.parameters?.map((p) => [p.name, p.type]),
    });
  return norm(a) === norm(b);
}
