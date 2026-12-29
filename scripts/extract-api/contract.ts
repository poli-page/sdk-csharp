// What the reference documents: the methods, params and error codes of the pinned API
// contract (contract.json of poli-page/api-contract), matched to the C# source through
// surface.map. Signatures and types are read from the source, prose from its XML docs.
// The build fails on a name it cannot match, so no list here is typed by hand.

import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { setTimeout } from 'node:timers/promises';
import type { XmlDocMember } from './xml-docs.js';

interface ContractParam {
  readonly name: string;
}

export interface Contract {
  readonly sdkMethods: ReadonlyArray<{
    readonly method: string;
    readonly route: string;
    readonly params: readonly ContractParam[];
  }>;
  readonly localHelpers: readonly string[];
  readonly routes: ReadonlyArray<{
    readonly method: string;
    readonly path: string;
    readonly responses: ReadonlyArray<{ readonly body: { readonly kind: string } }>;
  }>;
  readonly errors: ReadonlyArray<{
    readonly method: string;
    readonly route: string;
    readonly code: string;
  }>;
  readonly policy: {
    readonly apiCodes: Readonly<Record<string, number>>;
    readonly sdkErrors: Readonly<Record<string, unknown>>;
    readonly nonRetryableCodes: readonly string[];
  };
  readonly reservedCodes: Readonly<Record<string, number>>;
}

interface SurfaceMap {
  readonly files: readonly string[];
  readonly types: Readonly<Record<string, readonly string[]>>;
  readonly members: Readonly<Record<string, string>>;
  readonly params: Readonly<Record<string, string>>;
}

export interface ParamRow {
  readonly name: string;
  readonly type: string;
  readonly required: boolean;
  readonly description: string;
  readonly default?: string;
}

export interface MethodDoc {
  readonly slug: string;
  readonly displayName: string;
  readonly namespace: string;
  readonly memberId: string;
  readonly signature: string;
  readonly returnType: string;
  readonly parameters: readonly ParamRow[];
  readonly errorCodes: readonly string[];
  /** File names under `examples/`, the method's own first, then the one of the method it calls. */
  readonly exampleFiles: readonly string[];
}

export interface ErrorCode {
  readonly constant: string;
  readonly value: string;
  /** HTTP status, for a code the API answers. */
  readonly status?: number;
}

/** A method of the source, as written there. */
interface SourceMethod {
  readonly className: string;
  readonly name: string;
  readonly returnType: string;
  readonly params: ReadonlyArray<{ type: string; name: string; default?: string }>;
  /** The source from the signature to the next member's doc comment. */
  readonly body: string;
}

// The file helper is this SDK's own: the contract does not list it.
const FILE_HELPER = { method: 'renderToFile', file: 'src/PoliPage/PoliPageClient.cs' };
const INPUT_TYPE = 'RenderInput';
const DOWNLOADING = ['render.pdf', 'render.pdfStream'];

/** A GET tried again for about a minute on a dropped connection or a 5xx, as in the workflows. */
async function download(url: string, retries = 12): Promise<{ status: number; text: string }> {
  try {
    const response = await fetch(url);
    if (response.status < 500 || retries === 0) {
      return { status: response.status, text: await response.text() };
    }
  } catch (error) {
    if (retries === 0) throw error;
  }
  await setTimeout(5000);
  return download(url, retries - 1);
}

/** The contract of the commit api-contract.pin names; POLI_CONTRACT names a local copy. */
export async function loadContract(repoRoot: string): Promise<Contract> {
  const path = process.env['POLI_CONTRACT'];
  if (path) return JSON.parse(readFileSync(path, 'utf8')) as Contract;
  const sha = readFileSync(join(repoRoot, 'api-contract.pin'), 'utf8').split(' ')[0];
  const url = `https://raw.githubusercontent.com/poli-page/api-contract/${sha}/contract.json`;
  const { status, text } = await download(url);
  if (status !== 200) throw new Error(`extractor: ${url} answered ${status}`);
  return JSON.parse(text) as Contract;
}

function read(repoRoot: string, file: string): string {
  return readFileSync(join(repoRoot, file), 'utf8').replace(/\r\n/g, '\n');
}

/** One spelling of a name: `render.pdfStream`'s `pdfStream` and `PdfStreamAsync`. */
function fold(name: string): string {
  return name.toLowerCase().replace(/[^a-z0-9]/g, '').replace(/^async|async$/g, '');
}

function slugOf(method: string): string {
  return method.replace(/(?<=[a-z0-9])(?=[A-Z])/g, '-').replaceAll('.', '-').toLowerCase();
}

function sourceMethods(repoRoot: string, file: string): SourceMethod[] {
  const source = read(repoRoot, file);
  const className = /^public (?:sealed )?(?:partial )?(?:class|record) (\w+)/m.exec(source)?.[1];
  if (!className) throw new Error(`extractor: no public type in ${file}`);
  const declaration = /^[ \t]*public\s+(?:async\s+)?(Task(?:<[^()]*?>)?)\s+(\w+)\s*\(([^)]*)\)/gm;
  return [...source.matchAll(declaration)].map((match) => {
    const [text, returnType, name, list] = match;
    const end = source.indexOf('\n    /// ', match.index + text.length);
    const params = list!
      .split(/,(?![^<]*>)/)
      .map((p) => p.trim())
      .filter(Boolean)
      .map((p) => {
        const parts = /^(.+?)\s+(\w+)(?:\s*=\s*(.+))?$/.exec(p);
        if (!parts) throw new Error(`extractor: cannot read the param "${p}" of ${className}.${name}`);
        return { type: parts[1]!, name: parts[2]!, ...(parts[3] ? { default: parts[3] } : {}) };
      });
    const body = source.slice(match.index + text.length, end < 0 ? undefined : end);
    return { className, name: name!, returnType: returnType!, params, body };
  });
}

function inputProperties(repoRoot: string, surface: SurfaceMap): ParamRow[] {
  const file = surface.files.find((f) => f.endsWith(`/${INPUT_TYPE}.cs`));
  if (!file) throw new Error(`extractor: surface.map lists no ${INPUT_TYPE}.cs`);
  const property = /^\s*public\s+(required\s+)?(\S+)\s+(\w+)\s*\{\s*get;/gm;
  return [...read(repoRoot, file).matchAll(property)].map((m) => ({
    name: m[3]!,
    type: m[2]!,
    required: m[1] !== undefined,
    description: '',
  }));
}

function described(text: string | undefined, what: string): string {
  if (!text) throw new Error(`extractor: no XML doc for ${what}`);
  return text;
}

function errorCodesOf(
  contract: Contract,
  route: string,
  contractMethod: string,
  method: SourceMethod,
): string[] {
  const [verb, path] = route.split(' ');
  const codes = new Set(
    contract.errors
      .filter((e) => (e.method === '*' || e.method === verb) && (e.route === '*' || e.route === path))
      .map((e) => e.code),
  );
  // Raised by the SDK itself, whatever the API answers.
  codes.add('network_error').add('timeout').add('aborted');
  const answers = contract.routes.find((r) => r.method === verb && r.path === path);
  if (answers?.responses.some((r) => r.body.kind === 'json')) codes.add('invalid_response');
  if (DOWNLOADING.includes(contractMethod)) codes.add('DOWNLOAD_FAILED');
  if (method.params.some((p) => p.type === 'string' && p.name === 'path')) codes.add('io_error');
  return [...codes].sort();
}

/** Every method of the reference: the contract's, its local helpers and the file helper. */
export function referenceMethods(
  repoRoot: string,
  contract: Contract,
  xml: ReadonlyMap<string, XmlDocMember>,
): MethodDoc[] {
  const surface = JSON.parse(read(repoRoot, 'surface.map')) as SurfaceMap;
  const sources = [...new Set([...surface.files, FILE_HELPER.file])].flatMap((f) =>
    sourceMethods(repoRoot, f).map((m) => ({ ...m, file: f })),
  );
  const properties = inputProperties(repoRoot, surface);

  const find = (method: string): SourceMethod => {
    const [namespace, name] = method.split('.') as [string, string];
    const member = surface.members[method];
    const found = sources.find((s) =>
      member
        ? `${s.file}:${s.name}` === member
        : (surface.types[namespace] ?? []).includes(s.className) && fold(s.name) === fold(name),
    );
    if (!found) throw new Error(`extractor: ${method} of the contract is not in the source`);
    return found;
  };
  const operations = contract.sdkMethods.map((m) => ({ ...m, source: find(m.method) }));

  // The contract method a helper calls gives its route, and so its codes.
  const called = (helper: SourceMethod) => {
    for (const [, qualifier, name] of helper.body.matchAll(/(?:\b(\w+)\.)?\b(\w+)\s*\(/g)) {
      const operation = operations.find(
        (o) => o.source.name === name && o.source.className === (qualifier ?? helper.className),
      );
      if (operation) return operation;
    }
    throw new Error(`extractor: ${helper.className}.${helper.name} calls no method of the contract`);
  };

  const helpers = [
    ...contract.localHelpers.map((method) => ({ method, source: find(method) })),
    { method: FILE_HELPER.method, source: sources.find((s) => fold(s.name) === fold(FILE_HELPER.method))! },
  ];

  const entries = [
    ...operations.map((o) => ({ method: o.method, source: o.source, operation: o, covers: o.params })),
    ...helpers.map((h) => ({ ...h, operation: called(h.source), covers: [] })),
  ];
  const undocumented = sources.filter((s) => !entries.some((e) => e.source === s));
  if (undocumented.length > 0) {
    const names = undocumented.map((s) => `${s.className}.${s.name}`).join(', ');
    throw new Error(`extractor: public but in no page: ${names}`);
  }

  return entries.map(({ method, source, operation, covers }) => {
    const prefix = `M:PoliPage.${source.className}.${source.name}(`;
    const docs = [...xml.values()].filter((m) => m.name.startsWith(prefix));
    if (docs.length !== 1) throw new Error(`extractor: ${docs.length} XML docs for ${prefix}...)`);
    const doc = docs[0]!;

    // A contract param is in the signature, or a property of the input it takes.
    const inSignature = (name: string) =>
      source.params.some(
        (p) => fold(p.name) === fold(name) || surface.params[p.type.replace(/\?$/, '')] === name,
      );
    const takesInput = source.params.some((p) => p.type === INPUT_TYPE);
    const missing = covers.find(
      (c) => !inSignature(c.name) && !(takesInput && properties.some((p) => fold(p.name) === fold(c.name))),
    );
    if (missing) {
      throw new Error(
        `extractor: param ${missing.name} of ${method} is in neither its signature nor ${INPUT_TYPE}`,
      );
    }

    const parameters = source.params.flatMap((p) => {
      const row: ParamRow = {
        name: p.name,
        type: p.type,
        required: p.default === undefined,
        description: described(doc.params.get(p.name), `param ${p.name} of ${prefix}...)`),
        ...(p.default === undefined ? {} : { default: p.default }),
      };
      if (p.type !== INPUT_TYPE) return [row];
      const fields = properties.map((property) => {
        const id = `P:PoliPage.${INPUT_TYPE}.${property.name}`;
        const description = described(xml.get(id)?.summary, id);
        return { ...property, name: `${p.name}.${property.name}`, description };
      });
      return [row, ...fields];
    });

    const namespace = method.includes('.') ? source.className : '';
    const signature = source.params
      .map((p) => `${p.type} ${p.name}${p.default === undefined ? '' : ` = ${p.default}`}`)
      .join(', ');
    return {
      slug: slugOf(method),
      displayName: `client.${namespace ? `${namespace}.` : ''}${source.name}`,
      namespace,
      memberId: doc.name,
      signature: `${source.returnType} ${source.name}(${signature})`,
      returnType: source.returnType,
      parameters,
      errorCodes: errorCodesOf(contract, operation.route, operation.method, source),
      exampleFiles: [`${slugOf(method)}.cs`, `${slugOf(operation.method)}.cs`],
    };
  });
}

/** Every code of the contract, with the constant PoliPageErrorCode.cs gives it. */
export function errorCodes(repoRoot: string, contract: Contract): ErrorCode[] {
  const source = read(repoRoot, 'src/PoliPage/PoliPageErrorCode.cs');
  const constants = new Map(
    [...source.matchAll(/public const string (\w+) = "([^"]+)";/g)].map((m) => [m[2]!, m[1]!]),
  );
  const statuses: Record<string, number> = { ...contract.policy.apiCodes, ...contract.reservedCodes };
  const values = new Set([...Object.keys(statuses), ...Object.keys(contract.policy.sdkErrors)]);
  return [...values].sort().map((value) => {
    const constant = constants.get(value);
    if (!constant) throw new Error(`extractor: code ${value} has no constant in PoliPageErrorCode.cs`);
    const status = statuses[value];
    return { constant, value, ...(status === undefined ? {} : { status }) };
  });
}
