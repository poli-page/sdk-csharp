// Static registry of the public surface we ship docs for.
//
// Why a registry instead of a pure code-driven extractor: the .NET XML doc
// pipeline emits one <member> per public symbol with no structural grouping,
// so an MDX-shaped reference needs a hand-curated list of "what to surface"
// anyway. The XML supplies the prose; the registry supplies the topology.

export interface PublicMethod {
  /** Kebab-case slug used in `reference/methods/<slug>.mdx`. */
  readonly slug: string;
  /** Human-facing display name (e.g. `client.Render.PdfAsync`). */
  readonly displayName: string;
  /** XML doc member id, e.g. `M:PoliPage.Render.PdfAsync(PoliPage.RenderInput,PoliPage.RequestOptions,System.Threading.CancellationToken)`. */
  readonly memberId: string;
  /** File under `examples/` to embed in `## Example`. Missing file fails the build. */
  readonly exampleFile: string;
  /** Canonical method signature emitted into `<MethodSignature>`. */
  readonly signature: string;
  /** Parameter rows for `<ParamsTable>`. */
  readonly parameters: readonly PublicParam[];
  /** Return-type string for `## Returns`. Pass empty to omit the section. */
  readonly returns: string;
  /** Wire-level error codes for `<ErrorTable>`. */
  readonly errorCodes: readonly string[];
}

export interface PublicParam {
  readonly name: string;
  readonly type: string;
  readonly required: boolean;
  readonly description: string;
  readonly defaultValue?: string;
}

export interface PublicType {
  readonly name: string;
  readonly memberId: string;
  readonly kind: 'class' | 'record' | 'interface' | 'enum';
}

export interface PublicException {
  readonly name: string;
  readonly memberId: string;
  /** HTTP status range this exception covers, e.g. `401 / 403`. */
  readonly statusCode: string;
  /** Wire-level codes (PoliPageErrorCode constants) routed to this subclass. */
  readonly codes: readonly string[];
}

export const CLIENT_TYPE: PublicType = {
  name: 'PoliPageClient',
  memberId: 'T:PoliPage.PoliPageClient',
  kind: 'class',
};

// Wire-level codes (PoliPageErrorCode constants) each method can surface. Every
// entry is checked against PoliPageErrorCode.cs by `assertErrorCodesExist`.
const COMMON_ERRORS = [
  'MISSING_API_KEY',
  'INVALID_API_KEY',
  'API_KEY_EXPIRED',
  'FORBIDDEN',
  'PROJECT_OUT_OF_SCOPE',
  'PROJECT_ROLE_REQUIRED',
  'PROJECT_ACCESS_REQUIRES_PRO',
  'RATE_LIMIT_EXCEEDED',
  'timeout',
  'network_error',
  'aborted',
] as const;
const PREVIEW_ERRORS = [
  ...COMMON_ERRORS,
  'PROJECT_NOT_FOUND',
  'ENVIRONMENT_NOT_FOUND',
  'TEMPLATE_NOT_FOUND',
  'VALIDATION_ERROR',
  'TEMPLATE_UNSAFE',
] as const;
const RENDER_ERRORS = [...PREVIEW_ERRORS, 'invalid_response'] as const;
const RENDER_DOWNLOAD_ERRORS = [...RENDER_ERRORS, 'DOWNLOAD_FAILED'] as const;
const AUTH_ERRORS = [
  'MISSING_API_KEY',
  'INVALID_API_KEY',
  'API_KEY_EXPIRED',
  'FORBIDDEN',
  'RATE_LIMIT_EXCEEDED',
  'timeout',
  'network_error',
  'aborted',
  'invalid_response',
] as const;
const DOCUMENT_ERRORS = [...COMMON_ERRORS, 'DOCUMENT_NOT_FOUND'] as const;

const INPUT_PARAM: PublicParam = {
  name: 'input',
  type: 'RenderInput',
  required: true,
  description:
    'The project, template and data to render (Project + Template + Data), plus optional Metadata, Format, Orientation and Locale.',
};
const DOCUMENT_ID_PARAM: PublicParam = {
  name: 'id',
  type: 'string',
  required: true,
  description: 'The server-issued document identifier (e.g. `doc_…`).',
};
const SHA256_PARAM: PublicParam = {
  name: 'sha256',
  type: 'string',
  required: true,
  description:
    'SHA-256 of the PDF, 64 lowercase hexadecimal characters. Sent as given: the API answers anything else with `400 VALIDATION_ERROR`.',
};
const OPTIONS_PARAM: PublicParam = {
  name: 'options',
  type: 'RequestOptions?',
  required: false,
  description: 'Per-call overrides (IdempotencyKey, RequestTimeout, extra headers). Defaults to null.',
  defaultValue: 'null',
};
const CANCEL_PARAM: PublicParam = {
  name: 'cancellationToken',
  type: 'CancellationToken',
  required: false,
  description: 'Token to cancel the operation.',
  defaultValue: 'default',
};

export const PUBLIC_METHODS: readonly PublicMethod[] = [
  {
    slug: 'render-pdf',
    displayName: 'client.Render.PdfAsync',
    memberId:
      'M:PoliPage.Render.PdfAsync(PoliPage.RenderInput,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'render-pdf.cs',
    signature:
      'Task<byte[]> PdfAsync(RenderInput input, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [INPUT_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns: '`Task<byte[]>` — the raw PDF bytes.',
    errorCodes: RENDER_DOWNLOAD_ERRORS,
  },
  {
    slug: 'render-pdf-stream',
    displayName: 'client.Render.PdfStreamAsync',
    memberId:
      'M:PoliPage.Render.PdfStreamAsync(PoliPage.RenderInput,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'render-pdf-stream.cs',
    signature:
      'Task<Stream> PdfStreamAsync(RenderInput input, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [INPUT_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns:
      '`Task<Stream>` — a read-only stream of the PDF. It owns the underlying response: dispose it.',
    errorCodes: RENDER_DOWNLOAD_ERRORS,
  },
  {
    slug: 'render-document',
    displayName: 'client.Render.DocumentAsync',
    memberId:
      'M:PoliPage.Render.DocumentAsync(PoliPage.RenderInput,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'render-document.cs',
    signature:
      'Task<DocumentDescriptor> DocumentAsync(RenderInput input, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [INPUT_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns:
      '`Task<DocumentDescriptor>` — the stored document, with a short-lived `PresignedPdfUrl`.',
    errorCodes: RENDER_ERRORS,
  },
  {
    slug: 'render-preview',
    displayName: 'client.Render.PreviewAsync',
    memberId:
      'M:PoliPage.Render.PreviewAsync(PoliPage.RenderInput,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'render-preview.cs',
    signature:
      'Task<DocumentPreviewResult> PreviewAsync(RenderInput input, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [INPUT_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns: '`Task<DocumentPreviewResult>` — the HTML body (`Html`) and the page count (`PageCount`).',
    errorCodes: PREVIEW_ERRORS,
  },
  {
    slug: 'render-to-file',
    displayName: 'client.RenderToFileAsync',
    memberId:
      'M:PoliPage.PoliPageClient.RenderToFileAsync(PoliPage.RenderInput,System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'render-to-file.cs',
    signature:
      'Task RenderToFileAsync(RenderInput input, string path, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [
      INPUT_PARAM,
      {
        name: 'path',
        type: 'string',
        required: true,
        description: 'Destination file path. Existing files are overwritten.',
      },
      OPTIONS_PARAM,
      CANCEL_PARAM,
    ],
    returns: '',
    errorCodes: [...RENDER_DOWNLOAD_ERRORS, 'io_error'],
  },
  {
    slug: 'documents-get',
    displayName: 'client.Documents.GetAsync',
    memberId:
      'M:PoliPage.Documents.GetAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-get.cs',
    signature:
      'Task<DocumentDescriptor> GetAsync(string id, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [DOCUMENT_ID_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns: '`Task<DocumentDescriptor>` — the document, with a fresh `PresignedPdfUrl`.',
    errorCodes: [...DOCUMENT_ERRORS, 'DOCUMENT_GONE', 'invalid_response'],
  },
  {
    slug: 'documents-delete',
    displayName: 'client.Documents.DeleteAsync',
    memberId:
      'M:PoliPage.Documents.DeleteAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-delete.cs',
    signature:
      'Task DeleteAsync(string id, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [DOCUMENT_ID_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns: '',
    errorCodes: DOCUMENT_ERRORS,
  },
  {
    slug: 'documents-preview',
    displayName: 'client.Documents.PreviewAsync',
    memberId:
      'M:PoliPage.Documents.PreviewAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-preview.cs',
    signature:
      'Task<DocumentPreviewResult> PreviewAsync(string id, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [DOCUMENT_ID_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns: '`Task<DocumentPreviewResult>` — the HTML body (`Html`) and the page count (`PageCount`).',
    errorCodes: [...DOCUMENT_ERRORS, 'DOCUMENT_GONE'],
  },
  {
    slug: 'documents-thumbnails',
    displayName: 'client.Documents.ThumbnailsAsync',
    memberId:
      'M:PoliPage.Documents.ThumbnailsAsync(System.String,PoliPage.ThumbnailOptions,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-thumbnails.cs',
    signature:
      'Task<IReadOnlyList<Thumbnail>> ThumbnailsAsync(string id, ThumbnailOptions? thumbnailOptions = null, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [
      DOCUMENT_ID_PARAM,
      {
        name: 'thumbnailOptions',
        type: 'ThumbnailOptions?',
        required: false,
        description:
          'Optional Width, Format, Quality and Pages. Null, or options with nothing set, sends `{}` so every API default applies.',
        defaultValue: 'null',
      },
      OPTIONS_PARAM,
      CANCEL_PARAM,
    ],
    returns: '`Task<IReadOnlyList<Thumbnail>>` — one `Thumbnail` per page of the source document.',
    errorCodes: [...DOCUMENT_ERRORS, 'THUMBNAILS_NOT_AVAILABLE', 'invalid_response'],
  },
  {
    slug: 'documents-proof',
    displayName: 'client.Documents.ProofAsync',
    memberId:
      'M:PoliPage.Documents.ProofAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-proof.cs',
    signature:
      'Task<DocumentProofResult> ProofAsync(string id, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [DOCUMENT_ID_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns:
      '`Task<DocumentProofResult>` - the proof (`Proof`) and the same payload signed as a compact JWS (`Jws`). The SDK does not verify the signature.',
    errorCodes: [
      ...DOCUMENT_ERRORS,
      'PROOF_NOT_AVAILABLE',
      'PROOF_SIGNING_UNAVAILABLE',
      'invalid_response',
    ],
  },
  {
    slug: 'documents-verify',
    displayName: 'client.Documents.VerifyAsync',
    memberId:
      'M:PoliPage.Documents.VerifyAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-verify.cs',
    signature:
      'Task<VerifyResult> VerifyAsync(string sha256, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [SHA256_PARAM, OPTIONS_PARAM, CANCEL_PARAM],
    returns:
      '`Task<VerifyResult>` - the matching documents (`Matches`), newest first; an empty list when none matches.',
    errorCodes: [...COMMON_ERRORS, 'VALIDATION_ERROR', 'invalid_response'],
  },
  {
    slug: 'documents-verify-bytes',
    displayName: 'client.Documents.VerifyBytesAsync',
    memberId:
      'M:PoliPage.Documents.VerifyBytesAsync(System.ReadOnlyMemory{System.Byte},PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-verify.cs',
    signature:
      'Task<VerifyResult> VerifyBytesAsync(ReadOnlyMemory<byte> bytes, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [
      {
        name: 'bytes',
        type: 'ReadOnlyMemory<byte>',
        required: true,
        description:
          "The PDF's bytes. Exactly these bytes are hashed, locally; a slice of a larger buffer is hashed alone. They are never uploaded.",
      },
      OPTIONS_PARAM,
      CANCEL_PARAM,
    ],
    returns:
      '`Task<VerifyResult>` - the matching documents (`Matches`), newest first; an empty list when none matches.',
    errorCodes: [...COMMON_ERRORS, 'VALIDATION_ERROR', 'invalid_response'],
  },
  {
    slug: 'documents-verify-file',
    displayName: 'client.Documents.VerifyFileAsync',
    memberId:
      'M:PoliPage.Documents.VerifyFileAsync(System.String,PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'documents-verify.cs',
    signature:
      'Task<VerifyResult> VerifyFileAsync(string path, RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [
      {
        name: 'path',
        type: 'string',
        required: true,
        description:
          'Path of the PDF file. Only a regular file is read, as a stream in chunks, and never uploaded; a directory, a FIFO or a missing path is `io_error` and sends no request.',
      },
      OPTIONS_PARAM,
      CANCEL_PARAM,
    ],
    returns:
      '`Task<VerifyResult>` - the matching documents (`Matches`), newest first; an empty list when none matches.',
    errorCodes: [...COMMON_ERRORS, 'VALIDATION_ERROR', 'invalid_response', 'io_error'],
  },
  {
    slug: 'auth-whoami',
    displayName: 'client.Auth.WhoAmIAsync',
    memberId:
      'M:PoliPage.Auth.WhoAmIAsync(PoliPage.RequestOptions,System.Threading.CancellationToken)',
    exampleFile: 'auth-whoami.cs',
    signature:
      'Task<Identity> WhoAmIAsync(RequestOptions? options = null, CancellationToken cancellationToken = default)',
    parameters: [OPTIONS_PARAM, CANCEL_PARAM],
    returns: "`Task<Identity>` — the key's authentication, the key itself and its organization.",
    errorCodes: AUTH_ERRORS,
  },
];

export const PUBLIC_TYPES: readonly PublicType[] = [
  { name: 'PoliPageClient',         memberId: 'T:PoliPage.PoliPageClient',         kind: 'class' },
  { name: 'PoliPageClientOptions',  memberId: 'T:PoliPage.PoliPageClientOptions',  kind: 'record' },
  { name: 'Render',                 memberId: 'T:PoliPage.Render',                 kind: 'class' },
  { name: 'RequestOptions',         memberId: 'T:PoliPage.RequestOptions',         kind: 'record' },
  { name: 'RetryEvent',             memberId: 'T:PoliPage.RetryEvent',             kind: 'record' },
  { name: 'RenderInput',            memberId: 'T:PoliPage.RenderInput',            kind: 'record' },
  { name: 'RenderMetadata',         memberId: 'T:PoliPage.RenderMetadata',         kind: 'class' },
  { name: 'PoliPageErrorCode',      memberId: 'T:PoliPage.PoliPageErrorCode',      kind: 'class' },
];

export const PUBLIC_EXCEPTIONS: readonly PublicException[] = [
  { name: 'PoliPageException',                memberId: 'T:PoliPage.PoliPageException',                statusCode: 'any',       codes: ['*'] },
  { name: 'PoliPageAuthException',            memberId: 'T:PoliPage.PoliPageAuthException',            statusCode: '401 / 403', codes: ['MISSING_API_KEY', 'INVALID_API_KEY', 'API_KEY_EXPIRED', 'FORBIDDEN', 'PROJECT_OUT_OF_SCOPE', 'PROJECT_ROLE_REQUIRED', 'PROJECT_ACCESS_REQUIRES_PRO', 'ORGANIZATION_DELETION_SCHEDULED', 'ACCOUNT_DELETION_SCHEDULED', 'ORGANIZATION_PAYMENT_GRACE', 'ENVIRONMENT_PROTECTED', 'THUMBNAILS_NOT_AVAILABLE'] },
  { name: 'PoliPageNotFoundException',        memberId: 'T:PoliPage.PoliPageNotFoundException',        statusCode: '404',       codes: ['NOT_FOUND', 'PROJECT_NOT_FOUND', 'ENVIRONMENT_NOT_FOUND', 'PROJECT_NOT_IN_ENVIRONMENT', 'TEMPLATE_NOT_FOUND', 'DOCUMENT_NOT_FOUND', 'PROOF_NOT_AVAILABLE'] },
  { name: 'PoliPageGoneException',            memberId: 'T:PoliPage.PoliPageGoneException',            statusCode: '410',       codes: ['DOCUMENT_GONE'] },
  { name: 'PoliPageValidationException',      memberId: 'T:PoliPage.PoliPageValidationException',      statusCode: '400 / 422', codes: ['VALIDATION_ERROR', 'ENVIRONMENT_MISMATCH', 'TEMPLATE_ERROR', 'TEMPLATE_UNSAFE', 'EMPTY_DOCUMENT'] },
  { name: 'PoliPageRateLimitException',       memberId: 'T:PoliPage.PoliPageRateLimitException',       statusCode: '429',       codes: ['RATE_LIMIT_EXCEEDED', 'QUOTA_EXCEEDED', 'OVERAGE_CAP_EXCEEDED'] },
  { name: 'PoliPageNetworkException',         memberId: 'T:PoliPage.PoliPageNetworkException',         statusCode: '0',         codes: ['network_error'] },
  { name: 'PoliPageDownloadException',        memberId: 'T:PoliPage.PoliPageDownloadException',        statusCode: 'storage',   codes: ['DOWNLOAD_FAILED'] },
];
