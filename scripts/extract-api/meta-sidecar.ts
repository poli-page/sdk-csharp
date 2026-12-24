import type { MethodDoc } from './contract.js';
import type { ExceptionDoc } from './errors-page.js';

export function buildMetaSidecar(
  packageVersion: string,
  methods: readonly MethodDoc[],
  exceptions: readonly ExceptionDoc[],
): unknown {
  return {
    language: 'csharp',
    package: { kind: 'nuget', name: 'PoliPage', version: packageVersion },
    extractedAt: new Date().toISOString(),
    extractorVersion: '0.1.0',
    client: { name: 'PoliPageClient', kind: 'class' },
    methods: methods.map((m) => ({ slug: m.slug, name: m.displayName })),
    errors: exceptions.map((e) => ({ name: e.name, codes: e.codes })),
  };
}
