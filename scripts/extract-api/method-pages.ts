import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { MethodDoc } from './contract.js';
import { firstSentence, type XmlDocMember } from './xml-docs.js';

export function buildMethodPages(
  methods: readonly MethodDoc[],
  repoRoot: string,
  xml: ReadonlyMap<string, XmlDocMember>,
): Array<{ slug: string; mdx: string }> {
  const out: Array<{ slug: string; mdx: string }> = [];
  for (const m of methods) {
    const paths = m.exampleFiles.map((f) => join(repoRoot, 'examples', f));
    const examplePath = paths.find((p) => existsSync(p));
    if (!examplePath) throw new Error(`extractor: no example of ${m.displayName} in examples/`);
    const example = readFileSync(examplePath, 'utf8');
    const doc = xml.get(m.memberId);
    out.push({ slug: m.slug, mdx: renderMethodPage(m, example, doc) });
  }
  return out;
}

function renderMethodPage(
  method: MethodDoc,
  example: string,
  doc: XmlDocMember | undefined,
): string {
  const summary = doc?.summary || `${method.displayName} method.`;
  const description = firstSentence(summary);

  const parametersBlock =
    method.parameters.length === 0
      ? ''
      : `\n## Parameters\n\n<ParamsTable params={${JSON.stringify(method.parameters)}} />\n`;

  const returnText =
    method.returnType === 'Task' ? '' : doc?.returns || `\`${method.returnType}\``;
  const returnsBlock = returnText ? `\n## Returns\n\n${returnText}\n` : '';

  const errorRows = method.errorCodes.map((code) => ({
    code,
    when: 'See [errors](../../../production/errors/) for the full description.',
  }));
  const errorsBlock =
    errorRows.length === 0
      ? ''
      : `\n## Errors\n\n<ErrorTable errors={${JSON.stringify(errorRows)}} />\n`;

  return `---
title: ${method.displayName}
description: ${frontmatterString(description || method.displayName)}
sidebar:
  label: ${method.displayName}
---

import MethodSignature from '@preset/components/MethodSignature.astro';
import ParamsTable from '@preset/components/ParamsTable.astro';
import ErrorTable from '@preset/components/ErrorTable.astro';

<MethodSignature lang="csharp" code={\`${method.signature}\`} />

${summary}
${parametersBlock}${returnsBlock}${errorsBlock}
## Example

\`\`\`csharp
${example.trimEnd()}
\`\`\`

## See also
- [Errors](../../../production/errors/)
- [Configuration](../../../concepts/configuration/)
`;
}

/** A summary sentence as a YAML double-quoted scalar: a `: ` or a quote in it stays text. */
function frontmatterString(s: string): string {
  return JSON.stringify(s.replace(/\n/g, ' ').slice(0, 150));
}
