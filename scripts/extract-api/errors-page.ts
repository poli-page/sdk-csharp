import type { ErrorCode } from './contract.js';
import type { XmlDocMember } from './xml-docs.js';

export interface ExceptionDoc {
  readonly name: string;
  /** HTTP status range this exception covers, e.g. `401 / 403`. */
  readonly statusCode: string;
  readonly codes: readonly string[];
}

// The API's answers by HTTP status, as Internal/ErrorParsing.cs maps them to a subclass.
const BY_STATUS: ReadonlyArray<readonly [name: string, statuses: readonly number[]]> = [
  ['PoliPageAuthException', [401, 403]],
  ['PoliPageNotFoundException', [404]],
  ['PoliPageGoneException', [410]],
  ['PoliPageValidationException', [400, 422]],
  ['PoliPageRateLimitException', [429]],
];

export function exceptionDocs(codes: readonly ErrorCode[]): ExceptionDoc[] {
  return [
    { name: 'PoliPageException', statusCode: 'any', codes: ['*'] },
    ...BY_STATUS.map(([name, statuses]) => ({
      name,
      statusCode: statuses.join(' / '),
      codes: codes.filter((c) => statuses.includes(c.status ?? 0)).map((c) => c.value),
    })),
    { name: 'PoliPageNetworkException', statusCode: '0', codes: ['network_error'] },
    { name: 'PoliPageDownloadException', statusCode: 'storage', codes: ['DOWNLOAD_FAILED'] },
    { name: 'PoliPageInvalidResponseException', statusCode: '2xx', codes: ['invalid_response'] },
  ];
}

/** `` `a`, `b` and `c` `` */
function listed(values: readonly string[]): string {
  const quoted = values.map((v) => `\`${v}\``);
  return [quoted.slice(0, -1).join(', '), quoted.at(-1)].filter(Boolean).join(' and ');
}

export function buildErrorsPage(
  exceptions: readonly ExceptionDoc[],
  xml: ReadonlyMap<string, XmlDocMember>,
  codes: readonly ErrorCode[],
  nonRetryableCodes: readonly string[],
): string {
  const rows = exceptions.map((e) => {
    const doc = xml.get(`T:PoliPage.${e.name}`);
    return {
      code: e.name,
      when: doc?.summary || `${e.name} — see source for details.`,
      recovery: `HTTP ${e.statusCode}. Codes: ${e.codes.join(', ')}.`,
    };
  });
  // A code with no HTTP status is one the SDK raises itself.
  const own = codes.filter((c) => c.status === undefined).map((c) => c.value);

  const codeRows = codes.map((c) => `| \`${c.constant}\` | \`${c.value}\` |`).join('\n');

  return `---
title: Errors
description: Every exception type thrown by the Poli Page .NET SDK, plus the wire-level codes.
---

import ErrorTable from '@preset/components/ErrorTable.astro';

Every failure thrown by the SDK is a \`PoliPageException\` or a subclass: API errors, network failures, timeouts, a cancellation (\`aborted\`), download failures, invalid responses, file write failures and constructor validation. The base type exposes \`Code\`, \`StatusCode\`, \`Message\`, and \`RequestId\`. Compare \`Code\` against the \`PoliPageErrorCode\` constants for fine-grained branching when the subclass is too coarse.

## Exception hierarchy

<ErrorTable errors={${JSON.stringify(rows)}} />

## Wire-level codes

These constants live on the static \`PoliPageErrorCode\` class. The API codes are the exact strings the API returns in its JSON error body (the \`error\` field); ${listed(own)} are raised by the SDK itself; \`aborted\` is a cancellation of your own \`CancellationToken\` (see [Cancellation](../../production/cancellation/)). \`Code\` carries any other code the API returns, verbatim. \`UNKNOWN\`, the SDK's fallback when it has no more specific code, has no constant.

\`IsRetryable()\` is \`true\` for \`network_error\`, \`timeout\`, a 5xx and a 429, except ${listed(nonRetryableCodes)}, which waiting cannot fix; it is never \`true\` for \`aborted\` or \`DOWNLOAD_FAILED\`. The SDK retries by the same rule (see [Retries and idempotency](../../production/retries-and-idempotency/)).

\`\`\`csharp
using PoliPage;

catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.QuotaExceeded)
{
    // Not retried by the SDK: the quota lasts until the monthly reset.
}
\`\`\`

| Constant | Value |
|---|---|
${codeRows}
`;
}
