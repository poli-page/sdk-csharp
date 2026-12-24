import { execSync } from 'node:child_process';
import {
  readFileSync,
  writeFileSync,
  mkdirSync,
  rmSync,
  existsSync,
} from 'node:fs';
import { join, dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseXmlDocs, type XmlDocMember } from './xml-docs.js';
import { PUBLIC_TYPES, CLIENT_TYPE } from './registry.js';
import { errorCodes, loadContract, referenceMethods } from './contract.js';
import { buildClientPage } from './client-page.js';
import { buildMethodPages } from './method-pages.js';
import { buildTypesPage } from './types-page.js';
import { buildErrorsPage, exceptionDocs } from './errors-page.js';
import { buildRuntimeSupportPage } from './runtime-support-page.js';
import { buildMetaSidecar } from './meta-sidecar.js';

const HERE = dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = resolve(HERE, '..', '..');
const REFERENCE_OUT = resolve(
  REPO_ROOT,
  'docs',
  'src',
  'content',
  'docs',
  'reference',
);
const XML_CACHE = resolve(HERE, '.cache', 'PoliPage.xml');

interface DirectoryBuildProps {
  readonly version: string;
}

function readVersion(): string {
  // Directory.Build.props carries <Version>X.Y.Z</Version>. Cheap regex parse;
  // formal XML parsing would pull a dep for no benefit.
  const src = readFileSync(resolve(REPO_ROOT, 'Directory.Build.props'), 'utf8');
  const m = src.match(/<Version>([^<]+)<\/Version>/);
  return m?.[1]?.trim() ?? '0.0.0';
}

// The XML docs the compiler writes: those of a build already made (POLI_XML_DOCS), or of
// one made here. Every description comes from them, so there is no page without them.
function readXmlDocs(): XmlDocMember[] {
  const built = process.env['POLI_XML_DOCS'];
  if (!built) {
    mkdirSync(dirname(XML_CACHE), { recursive: true });
    execSync(
      `dotnet build src/PoliPage/PoliPage.csproj -c Release ` +
        `-p:DocumentationFile=${XML_CACHE} ` +
        `-p:GenerateDocumentationFile=true ` +
        `-p:TargetFrameworks=net8.0 -p:TargetFramework=net8.0 ` +
        `--nologo -v quiet`,
      { cwd: REPO_ROOT, stdio: 'inherit' },
    );
  }
  return parseXmlDocs(readFileSync(built || XML_CACHE, 'utf8'));
}

async function run(): Promise<void> {
  const version = readVersion();
  const contract = await loadContract(REPO_ROOT);
  const xmlIndex = new Map(readXmlDocs().map((m) => [m.name, m]));
  const methods = referenceMethods(REPO_ROOT, contract, xmlIndex);
  const codes = errorCodes(REPO_ROOT, contract);
  const exceptions = exceptionDocs(codes);

  // Every page is built before the last ones are removed: a failure leaves them in place.
  const pages: ReadonlyArray<readonly [file: string, text: string]> = [
    ['client.mdx', buildClientPage(CLIENT_TYPE, xmlIndex, methods)],
    ...buildMethodPages(methods, REPO_ROOT, xmlIndex).map(
      (page) => [join('methods', `${page.slug}.mdx`), page.mdx] as const,
    ),
    ['types.mdx', buildTypesPage(PUBLIC_TYPES, xmlIndex)],
    ['errors.mdx', buildErrorsPage(exceptions, xmlIndex, codes, contract.policy.nonRetryableCodes)],
    ['runtime-support.mdx', buildRuntimeSupportPage(version)],
    ['_meta.json', JSON.stringify(buildMetaSidecar(version, methods, exceptions), null, 2) + '\n'],
  ];

  if (existsSync(REFERENCE_OUT)) rmSync(REFERENCE_OUT, { recursive: true, force: true });
  mkdirSync(join(REFERENCE_OUT, 'methods'), { recursive: true });
  for (const [file, text] of pages) writeFileSync(join(REFERENCE_OUT, file), text, 'utf8');

  console.log(`extractor: wrote ${REFERENCE_OUT}`);
}

await run();
