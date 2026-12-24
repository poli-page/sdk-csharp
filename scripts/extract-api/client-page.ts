import type { XmlDocMember } from './xml-docs.js';
import type { MethodDoc } from './contract.js';
import type { PublicType } from './registry.js';

export function buildClientPage(
  client: PublicType,
  xml: ReadonlyMap<string, XmlDocMember>,
  methods: readonly MethodDoc[],
): string {
  const doc = xml.get(client.memberId);
  const lede =
    doc?.summary ||
    'The PoliPage client — the single entry point to the .NET SDK.';
  const namespaces = [...new Set(methods.map((m) => m.namespace).filter(Boolean))].map((name) => {
    const links = methods
      .filter((m) => m.namespace === name)
      .map((m) => `[\`${m.displayName.split('.').at(-1)}\`](./methods/${m.slug}/)`);
    return `- \`${name}\`: ${links.join(', ')}`;
  });
  const own = methods
    .filter((m) => !m.namespace)
    .map((m) => `[\`${m.displayName.split('.').at(-1)}\`](./methods/${m.slug}/)`);

  return `---
title: Client
description: The PoliPageClient class — the only entry point to the .NET SDK.
---

import MethodSignature from '@preset/components/MethodSignature.astro';

<MethodSignature lang="csharp" code={\`public sealed class PoliPageClient : IDisposable\`} />

${lede}

## Constructor

The constructor takes a single \`PoliPageClientOptions\` record. The only required field is \`ApiKey\`. See [\`PoliPageClientOptions\`](../types/) for every field.

\`\`\`csharp
var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});
\`\`\`

## Namespaces

The client exposes the operations through namespaced properties:

${namespaces.join('\n')}

The client itself has ${own.join(', ')}.

## See also
- [Types](../types/)
- [Errors](../errors/)
- [Runtime support](../runtime-support/)
`;
}
