# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `ThumbnailOptions.ShortSide`: the short side of each page in pixels, whatever its
  orientation. `Width` is its former name, marked `[Obsolete]`; the API refuses both together.
- `Render.PreviewAsync(input)`: renders a project template to HTML without storing a
  document (`POST /v1/preview`) and returns the HTML and its page count, as a
  `DocumentPreviewResult`, like `Documents.PreviewAsync`.
- `Auth.WhoAmIAsync()`, on the new `client.Auth`: the identity of the client's API key
  (`GET /v1/me`), as an `Identity` with `Auth` (`IdentityAuth`), `Key` (`IdentityKey`) and
  `Org` (`IdentityOrg`). The `user` of a session is not exposed.
- `DocumentDescriptor.Diagnostics` (`IReadOnlyList<Diagnostic>?`): what a render did without
  failing it, such as a clipped element, a missing asset or a dropped font. Each `Diagnostic`
  has a `Kind` and a `Message`, plus `ElementId` or `Path` when the API sends them. `Kind` is
  an open set (`clipped`, `missing-asset`, `dropped-font`, `missing-character`,
  `ignored-attribute`, `ignored-style`): an unknown value is passed through unchanged. The list is
  empty when there is nothing to report, and
  `null` when the response has no such field (`Documents.GetAsync`, an older API).
- `DocumentDescriptor.DeleteAfter` (`DateTimeOffset?`) and `DocumentDescriptor.Storage`
  (`string?`), on the descriptor of `Render.DocumentAsync` and `Documents.GetAsync`: an
  ephemeral document is deleted at `DeleteAfter` (`null` for a permanent one). `Storage` is an
  open set (`ephemeral`, `permanent`): an unknown value is passed through unchanged. Both are
  `null` when the API does not send them. The SDK never compares `DeleteAfter` with its clock;
  a deleted document is the API's `410 DOCUMENT_GONE`.
- Known error codes `OrganizationDeletionScheduled` (`ORGANIZATION_DELETION_SCHEDULED`, 401),
  `AccountDeletionScheduled` (`ACCOUNT_DELETION_SCHEDULED`, 401), `EnvironmentNotFound`
  (`ENVIRONMENT_NOT_FOUND`, 404), `StorageError` (`STORAGE_ERROR`, 500, retried like any 5xx)
  and `TemplateHtmlMissing` (`TEMPLATE_HTML_MISSING`, 500, retried like any 5xx).
- Known error code `UnsupportedFeature` (`UNSUPPORTED_FEATURE`, 422, not retried), answered
  by the render, preview and thumbnails calls, as a `PoliPageValidationException`.
- The test run calls the API contract's census, which compares the methods of `client.Render`,
  `client.Documents` and `client.Auth`, their parameters (and whether each is required), the
  thumbnail options and the error codes with the contract, both ways, and accounts for every
  public member of `PoliPageClient`. `surface.map` lists the files it reads.
- The reference pages of the docs site take their methods, parameters and error codes from
  the API contract: every method of the client has a page, and each page lists the codes of
  its route. The test run checks their coverage with the contract's `check-consumer.py`.

### Changed

- `main` carries the version of the next release, `0.33.0`, so a `ProjectReference` to a
  checkout of a commit builds with it.
- `scripts/check-contract-version.sh`, run by the Release workflow, also refuses a release
  that removes a public symbol of the last release, or renames a parameter, without a
  breaking bump (a new major, or a new minor while on 0.x). Without a version it checks `<Version>`.
- **Breaking:** the parameter `documentId` of `Documents.GetAsync`, `DeleteAsync`,
  `PreviewAsync`, `ThumbnailsAsync` and `ProofAsync` is named `id`, as in the SDK
  specification. A call that names the argument (`documentId: …`) no longer compiles; see
  [MIGRATION.md](MIGRATION.md).
- The `User-Agent` of every API request is `poli-page-sdk-csharp/<version>`, the name the API
  contract gives this SDK. It was `poli-page-sdk-dotnet/<version>`.
- CI and the Release workflow pin the API contract v0.33.0-dev.2
  ([poli-page/api-contract](https://github.com/poli-page/api-contract), contract format 6),
  whose document descriptor carries `deleteAfter` and `storage`. The SDK passes every case
  it has to run, including the `render.preview` and `auth.whoami` cases added in v0.25.0,
  and the test run fails unless each of them passed, or when `POLI_CONTRACT` is not set.
  The session error codes (`MISSING_ORG_CONTEXT`, `SESSION_EXPIRED`,
  `MFA_ENROLMENT_REQUIRED`, `NOT_A_MEMBER`, `CLIENT_VERSION_UNSUPPORTED`) are carried
  verbatim in `PoliPageException.Code` and mapped by their HTTP status; they have no
  `PoliPageErrorCode` constant. In this contract `documents.thumbnails` no longer answers
  `OVERAGE_CAP_EXCEEDED`; the constant stays, for the render calls.

### Removed

- **Breaking:** `PoliPageErrorCode.Unknown` is no longer public. The SDK still sets
  `PoliPageException.Code` to `UNKNOWN` where it did; see [MIGRATION.md](MIGRATION.md).

### Fixed

- The README and the Observability page no longer name a `PoliPage` activity source: the SDK
  creates none. They show how to start an activity of your own from `OnRequest` and
  `OnResponse` instead, and list all four callbacks.
- The docs and comments say that `sandbox` documents expire at most 7 days after
  creation, not 30 days.

## [0.19.0] - 2026-12-05

### Added

- `DocumentDescriptor.Sha256`: the SHA-256 of the rendered PDF. It is `null` for a
  document with no recorded hash, and for a descriptor from an API older than 0.19.
- `Documents.ProofAsync(id)`: the proof of a document's generation and the same
  payload signed by Poli Page (`DocumentProofResult`, with `DocumentProof`,
  `DocumentProofDocument` and `DocumentProofHashes`). It also answers for a deleted
  or expired document. The SDK does not verify the signature; use a JOSE library
  with `/.well-known/jwks.json`.
- `Documents.VerifyAsync(sha256)`, `Documents.VerifyBytesAsync(bytes)` and
  `Documents.VerifyFileAsync(path)`: find the documents whose PDF has a given
  SHA-256 (`VerifyResult`, with `IntegrityMatch`). The two helpers hash locally and
  never upload the PDF; `VerifyFileAsync` reads a regular file as a stream, and
  throws `io_error` (`Failed to read file: <reason>`, no request sent) for a file
  it cannot read.
- Known error codes `ProofNotAvailable` (`PROOF_NOT_AVAILABLE`, 404: the document
  has no recorded hash) and `ProofSigningUnavailable`
  (`PROOF_SIGNING_UNAVAILABLE`, 503, retried like any 5xx).

### Changed

- CI and the Release workflow pin the API contract v0.19.0
  ([poli-page/api-contract](https://github.com/poli-page/api-contract)), which
  lists the proof and verify calls and `sha256` on the descriptor.

## [0.18.0] - 2026-12-04

### Added

- Known error codes `ProjectRoleRequired` (`PROJECT_ROLE_REQUIRED`, 403: your
  role on this restricted project is too low)
  and `ProjectAccessRequiresPro` (`PROJECT_ACCESS_REQUIRES_PRO`, 403:
  project-level access needs the Pro plan or above). Both raise
  `PoliPageAuthException`, carry the API code verbatim and are never retried.

### Changed

- CI and the Release workflow pin the API contract v0.18.0
  ([poli-page/api-contract](https://github.com/poli-page/api-contract)), which
  lists `PROJECT_ROLE_REQUIRED`.

## [0.17.0] - 2026-12-01

### Added

- Known error codes `ApiKeyExpired` (`API_KEY_EXPIRED`, 401: the key's expiry has
  passed) and `ProjectOutOfScope` (`PROJECT_OUT_OF_SCOPE`, 403: the key is
  restricted to other projects than the one rendered). Both raise
  `PoliPageAuthException`, carry the API code verbatim and are never retried.

### Changed

- Conformance with the Poli Page API contract v0.17.0: the contract pin of the
  CI and release workflows moves from v0.15.0 to v0.17.0. `InvalidApiKey` now
  also covers a revoked key, a deleted environment and a disabled or deleted
  service account.

## [0.15.0] - 2026-11-17

Conformance with the Poli Page API contract v0.15.0
([poli-page/api-contract](https://github.com/poli-page/api-contract)). The
SDK shares its major.minor with the Poli Page API, so it moves from 0.13 to
0.15. No public API changes: upgrading needs no code change.

### Fixed

- The attempt timeout, the download timeout and the idle timeout of a streamed
  download never fire early. They used `CancellationTokenSource(timeout)`, which
  reads a coarse clock (about 15.6 ms on Windows) and can wake up to one tick
  before the bound; they now wait again for the rest, as the retry sleep does.
- A `RequestTimeout` (or `RequestOptions.RequestTimeout`) above about 49.7 days,
  the longest single timer .NET accepts, threw `ArgumentOutOfRangeException` on
  every call. It is now honoured, in several waits; `TimeSpan.MaxValue` never
  fires.
- Docs: the reference pages of `Render.PdfAsync`, `Render.PdfStreamAsync`,
  `Render.DocumentAsync` and `RenderToFileAsync` list `TEMPLATE_UNSAFE` among
  their errors (400: the template, a partial or an SVG asset holds an
  injection attempt; the message names it; not retried), and the exceptions
  table lists it under `PoliPageValidationException`.

### Changed

- CI and the Release workflow pin the API contract v0.15.0
  ([poli-page/api-contract](https://github.com/poli-page/api-contract)), format
  2: the harness also checks `expect.minCallMs`, the shortest time a call may
  take, on a monotonic clock (the `timeout.hang` and `download.timeout` cases
  use it instead of a per-request `minGapMsBefore`), and the new rule
  R-WAIT-FULL, no wait ends early, which the first fix above implements.

## [0.13.0] - 2026-11-02

Conformance with the Poli Page API contract v0.13.0
([poli-page/api-contract](https://github.com/poli-page/api-contract)). The
SDK now shares its major.minor with the Poli Page API, so it moves from 0.11
to 0.13. See [MIGRATION.md](MIGRATION.md#from-0110-to-0130) for the upgrade
guide.

### Added

- `invalid_response`: a 2xx answer whose body is not JSON, from a call that
  expects JSON (the API call of `Render.PdfAsync`, `Render.PdfStreamAsync` and
  `Render.DocumentAsync`, `Documents.GetAsync`, `Documents.ThumbnailsAsync`),
  throws the new `PoliPageInvalidResponseException`, with
  `Code == PoliPageErrorCode.InvalidResponse`, the message
  `Invalid response: HTTP <status> body is not JSON`, the real 2xx as
  `StatusCode`, the answer's `X-Request-Id` as `RequestId`, and the JSON
  parser's error as `InnerException`. It is never retried, `IsRetryable()` is
  `false`, and `OnError` receives it. Such a body usually comes from a proxy
  or a captive portal between the SDK and the API. `Documents.PreviewAsync`
  (HTML) and `Documents.DeleteAsync` (body ignored) are unchanged.
- `io_error`: `RenderToFileAsync` throws `PoliPageException` with
  `Code == PoliPageErrorCode.IoError` when it cannot write the file (creating
  a parent directory, opening, writing or moving it into place). No status,
  the message `Failed to write PDF: <reason>` with the file system's own text,
  that exception as `InnerException`, never retried.
- `ToPayload()` answers `Status` 502 for `invalid_response`. The exception's
  own `StatusCode` keeps the real 2xx.
- The Release workflow checks that the API contract pinned for the tests has
  the release tag's major.minor, and that `ci.yml` and `release.yml` pin the
  same contract commit (`scripts/check-contract-version.sh`), and
  [RELEASING.md](RELEASING.md) states the versioning rules.

### Changed

- **BREAKING**: a 2xx whose body is not JSON threw a raw
  `System.Text.Json.JsonException`; it now throws
  `PoliPageInvalidResponseException` (above). An empty 2xx body from those
  calls is `invalid_response` too.
- **BREAKING**: `RenderToFileAsync` failures to write the file threw raw
  `IOException` / `UnauthorizedAccessException`; they now throw `io_error`
  (above).
- **BREAKING**: `RequestTimeout` (or the call's `RequestOptions.RequestTimeout`)
  bounds the presigned-URL PDF download. Before, only the download client's
  `HttpClient.Timeout` (100 s by default) bounded the wait for the storage's
  headers, and the PDF body had no bound. Now `Render.PdfAsync` and
  `DocumentDescriptor.DownloadPdfAsync` are bounded for the whole download;
  for `Render.PdfStreamAsync` and `RenderToFileAsync` it is an idle timeout,
  the wait for the storage's answer and each read of the stream, so a large
  PDF read at the caller's pace is not cut off. Raise `RequestTimeout` if your
  PDFs take longer than it to download.
- **BREAKING**: a download that outlasts its timeout throws
  `PoliPageDownloadException` with the message
  `Failed to download PDF: timeout` (was `Failed to download PDF: network error`).
  No status, never retried. This includes the `HttpClient.Timeout` of a
  `DownloadHttpClient` you inject, when it fires first.
- The download client the SDK creates (when `DownloadHttpClient` is not set)
  has no `HttpClient.Timeout` of its own any more: `RequestTimeout` bounds it,
  so a `RequestTimeout` above 100 s now applies to downloads too.
- `RenderToFileAsync` creates the missing parent directories, writes to a
  temporary file in the target's directory and moves it over the target only
  once the PDF is complete. When anything fails (the render, the download, the
  write or a cancellation), the target is left as it was: an existing file
  keeps its content and a missing one is not created. The directory and the
  temporary file are prepared before the render, so a path that cannot be
  written costs no render. So does an existing target that is not a regular
  file (a directory, a FIFO, a device, a socket:
  `Failed to write PDF: <target>: not a regular file`) or that the process
  may not write (its mode for the effective user, or the `ReadOnly`
  attribute on Windows): `io_error`, and the target is not replaced. The
  target is checked from its attributes, never opened, so a FIFO cannot
  block the call.
- `RenderToFileAsync` on a symbolic link replaces the file the link points at
  (a relative link resolved against the real directory that holds it), so the
  link stays a link. An existing file keeps its permissions on Unix. The move
  gives the file a new inode, so its owner becomes the user that writes it,
  and a hard link to the old file keeps the old content.
- **BREAKING**: `PoliPageErrorPayload` serializes with exactly the keys
  `code`, `message`, `status` and `requestId`, the same in every Poli Page
  SDK, whatever the `JsonSerializerOptions` naming policy. It followed the
  serializer's naming before, so the default options wrote `Code`, `Message`,
  `Status` and `RequestId`. The C# properties keep their names.

## [0.11.0] - 2026-10-30

Conformance with the Poli Page API contract v1.3.0
([poli-page/api-contract](https://github.com/poli-page/api-contract)). See
[MIGRATION.md](MIGRATION.md#from-0100-to-0110) for
the upgrade guide.

### Changed

- **BREAKING**: `QUOTA_EXCEEDED` and `OVERAGE_CAP_EXCEEDED` (429) and
  `STORAGE_ACCESS_DENIED` (502) are no longer retried, even with a
  `Retry-After` header, and `IsRetryable()` now returns `false` for them (it
  returned `true` for any 429 or 5xx). They last until the monthly reset or
  until the bucket access is restored, so the SDK used to wait up to 30 s per
  retry for nothing. `RATE_LIMIT_EXCEEDED` and every other 429 and 5xx are
  still retried.
- **BREAKING**: `IsRetryable()` is `false` for every `DOWNLOAD_FAILED`,
  whatever the storage status: it was `true` for a storage 5xx or 429. The
  SDK never retried the download itself, and still does not.
- **BREAKING**: cancelling the `CancellationToken` of a call throws
  `PoliPageException` with `Code == PoliPageErrorCode.Aborted` (message
  `Request was aborted`, the `OperationCanceledException` as
  `InnerException`) instead of letting `OperationCanceledException`
  propagate: during an attempt, during the wait before a retry (at once), and
  while a PDF is read, from `Render.PdfAsync`, `DocumentDescriptor.DownloadPdfAsync`,
  `RenderToFileAsync` or the stream of `Render.PdfStreamAsync` (a `CopyToAsync`
  of that stream cancelled while its destination writes included). `aborted` is never retried and
  `OnError` now receives it. `catch (OperationCanceledException)` around an
  SDK call no longer catches a cancellation; catch `PoliPageException` with
  `Code == PoliPageErrorCode.Aborted`.
- **BREAKING**: `RetryEvent.Attempt` is the number of the attempt about to
  start, as `RequestEvent.Attempt` numbers it: `2` for the first retry (it was
  `1`).
- **BREAKING**: `Documents.GetAsync`, `PreviewAsync`, `ThumbnailsAsync` and
  `DeleteAsync` send an empty or whitespace id to the API, which answers it
  (an empty id reaches no route: `404 NOT_FOUND`), instead of throwing
  `ArgumentException`. A `null` id still throws `ArgumentNullException`.
- **BREAKING**: a timeout of the presigned-URL download (the
  `DownloadHttpClient`'s `Timeout`, which bounds the wait for the storage's
  response headers; the PDF body read has no SDK time bound) throws `PoliPageDownloadException`
  (`DOWNLOAD_FAILED`, `Failed to download PDF: network error`, no status, the
  `TaskCanceledException` as `InnerException`) instead of a raw
  `TaskCanceledException`. Every download failure is now `DOWNLOAD_FAILED`.
- SDK error messages are the exact texts of the SDK specification:
  - `network_error`: `Network request failed` (was `Network error during request.`);
    the `HttpRequestException` is still the `InnerException`.
  - `timeout`: `Request timed out after <ms>ms`, the attempt's timeout in
    milliseconds (was `Request timed out.`). When an injected `HttpClient`'s
    own, shorter `Timeout` fires first, the message names that bound.
  - `invalid_options` for a missing key: `apiKey is required` (was
    `PoliPage: ApiKey is required.`).
  - `DOWNLOAD_FAILED`: `Failed to download PDF: HTTP <status>` (was
    `Presigned download failed: HTTP <status>`), and
    `Failed to download PDF: network error` when no complete answer came
    back (was `Presigned download failed: network error.`).
- `Retry-After` is read as integer seconds or an HTTP-date only, clamped to
  0–30 s. An integer too large for an `int` now clamps to 30 s (it was
  ignored, and the backoff applied). `PoliPageRateLimitException.RetryAfter`
  follows the same rule. `Retry-After-Ms` is ignored, as before.
- An API answer's whole body is read inside its attempt, under
  `RequestTimeout`. A 2xx answer cut mid-body is a `network_error` and one
  that stalls a `timeout`, both retried; an error answer whose body fails while
  it is read is `INTERNAL_ERROR` with the message `HTTP <status>`, its real
  status and `X-Request-Id`, the read error as `InnerException`, and is
  retried by its status (a 503 yes, a 400 no). A render whose 2xx answer is cut
  was already stored by the API, so its retry can store a second document.
- `OnResponse` fires once the 2xx body is read, and its `DurationMs` covers
  the body; it never fires for a 2xx whose body failed.
- `RequestTimeout` bounds each attempt, connection, headers and body
  together, whatever `HttpClient` you inject, even one whose handler ignores
  cancellation. The `HttpClient` the SDK creates for API calls, and the
  `"PoliPage"` client `AddPoliPage` registers, no longer have
  `HttpClient.Timeout`'s 100 s default, which cut a longer `RequestTimeout`
  short.
- The request id of an API error is the `X-Request-Id` header, as the SDK
  specification defines it; the body's `requestId` is the fallback.

### Fixed

- A GET or DELETE (`Documents.GetAsync`, `PreviewAsync`, `DeleteAsync`) and
  the presigned download are never sent again behind the SDK's back.
  SocketsHttpHandler resent a request without content up to three more times
  when its connection closed before any answer, on a reused keep-alive
  connection or a fresh one: those sends were not counted by `MaxRetries` nor
  reported to `OnRequest`, and the download, which the SDK never retries, was
  retried. Every SDK request now carries content (an empty body,
  `Content-Length: 0`, on GET and DELETE), so the failure surfaces as
  `network_error` and goes through the SDK's own retry, or as
  `DOWNLOAD_FAILED`. A POST (`Render.*`, `Documents.ThumbnailsAsync`) was
  never resent. Every request is also pinned to HTTP/1.1, even through an
  injected `HttpClient` whose `DefaultRequestVersion` asks for HTTP/2, where
  the handler resends a refused or unprocessed stream by itself.
- A failure while the PDF body is read no longer escapes as the HTTP stack's
  exception: `Render.PdfAsync`, `DocumentDescriptor.DownloadPdfAsync` and
  reads of the `Render.PdfStreamAsync` stream throw `DOWNLOAD_FAILED`
  (`Failed to download PDF: network error`, the read error as
  `InnerException`), or `aborted` on cancellation.
- A retry wait is never shorter than its delay: when the timer fires early,
  the SDK waits again for the rest, on the monotonic clock.
- Docs: the retries page no longer claims the API deduplicates on
  `Idempotency-Key`. It does not: the key is stable across the retries of one
  call, and a render retried after a late 5xx, a `timeout` or a
  `network_error` can store a second document. The `DownloadHttpClient` docs
  no longer say the API client is used when it is unset.

### Added

- Known error code `PoliPageErrorCode.TemplateUnsafe` (`TEMPLATE_UNSAFE`,
  400: the template, a partial or an SVG asset holds an injection attempt;
  the message names it; not retried), next to `TemplateError`.
- `tests/PoliPage.Tests/Contract` runs every SDK case of the API contract
  against a local mock server, with the SDK's own `HttpClient` and through an
  injected one. CI pins the contract by commit (`poli-page/api-contract`
  action) and Dependabot proposes each new version. Run it locally with
  `POLI_CONTRACT=<path to contract.json> dotnet test`.

## [0.10.0] - 2026-10-27

Breaking: implements the environments contract. A key carries its
environment (`pp_{env}_…`, e.g. `pp_sandbox_…`, `pp_live_…`,
`pp_staging_…`) and a render uses the project's copy published in that
environment. There is no deprecation window and no compatibility shim.
See [MIGRATION.md](MIGRATION.md#from-09x-to-0100) for the upgrade guide.

### Removed

- **BREAKING**: `Render.PreviewAsync` and `PreviewResult`: the API removed
  `POST /v1/render/preview`. `Documents.PreviewAsync(id)` (the stored HTML of
  a rendered document) is unchanged.
- **BREAKING**: `InlineModeInput` (inline-HTML rendering) and the abstract `RenderInput`
  base record.
- **BREAKING**: `ProjectModeInput.Version` and `DocumentDescriptor.Version`: there are no
  versions to pick.
- **BREAKING**: `PoliPagePaymentRequiredException`: no route the SDK calls answers `402`;
  payment grace is `403 ORGANIZATION_PAYMENT_GRACE`.
- **BREAKING**: `PoliPageErrorCode` constants `VersionNotFound`, `InvalidVersionFormat`,
  `VersionRequired`, `InvalidVersionForKeyEnv`, `MissingProjectOrTemplate`,
  `Gone` (the API answers `410 DOCUMENT_GONE`), `PaymentRequired` and
  `StorageRequired`.

### Changed

- **BREAKING**: `ProjectModeInput` is renamed `RenderInput` and is the only render input.
  It is a sealed record with seven body fields: `Project`, `Template`,
  `Data` (required) and `Metadata`, `Format`, `Orientation`, `Locale`
  (optional). `Data` is now `required`. Unset optional fields are omitted
  from the body, never sent as `null`.
- **BREAKING**: API errors: the code is read from the body's `code` field, else its `error`
  field, else `unknown_error`; it is never guessed from the HTTP status. A
  body that is not JSON gives `INTERNAL_ERROR` with the real status. The
  message is `detail`, else `title`, else `message`, else `HTTP <status>`
  (the HTTP reason phrase is no longer used). Unknown codes pass through
  verbatim.
- `DocumentDescriptor.Environment` is documented as any environment name
  (e.g. `sandbox`, `live`, `staging`) and is returned unchanged.
- **BREAKING**: `ThumbnailOptions.Width` and `ThumbnailOptions.Format` are nullable with no
  SDK default (they used to send `200` and `png`). An unset option is not
  sent. `Documents.ThumbnailsAsync(id)` takes the options as an optional
  parameter; with none set the body is `{}` and the API defaults apply
  (width 400, `jpeg`). The SDK does not check option bounds; the API answers
  `400 VALIDATION_ERROR`.
- `Documents.DeleteAsync` is documented as idempotent: the API answers `204`
  for an already-deleted document too.
- **BREAKING**: The default code of `PoliPageGoneException` is `DOCUMENT_GONE`.
- README, docs site and `samples/Demo` follow the environments contract:
  the quick start renders `getting-started`/`welcome` with a `sandbox` key
  and no version, the "Authentication & environments" section carries the
  key table and the full-key regex, and previews and inline HTML point to
  the playground (https://play.poli.page).
- The demo asks for a `sandbox` key, checks a pasted key against the
  full-key regex only, and ends with the `not-found` step (a render of a
  template that does not exist, `404 TEMPLATE_NOT_FOUND`), printing the
  error's code, status, message and request id.
- The docs site's error-code table is generated from `PoliPageErrorCode`,
  so it no longer lists retired codes.

### Added

- `ThumbnailFormat.Webp`.
- `PoliPageErrorCode` constants for the API codes `PublishInProgress`,
  `EnvironmentMismatch`, `ProjectNotInEnvironment`, `TemplateNotFound`,
  `DocumentGone`, `EnvironmentProtected`, `OrganizationPaymentGrace`,
  `EmptyDocument`, `StorageAccessDenied`, `OrganizationMigrating`,
  `ProjectNotFound`, `TemplateError`, `ThumbnailsNotAvailable`,
  `RateLimitExceeded`, `RenderBodyTooLarge`, `DocumentTooLarge`,
  `RenderTimeout`, and `InternalError`, which the API already returned.
- `503 PUBLISH_IN_PROGRESS` (a render waiting on a publish) is retried like
  any other 5xx and honours `Retry-After`; no new option is needed.
- Integration tests (`tests/PoliPage.IntegrationTests`, trait
  `Category=Integration`) render `getting-started`/`welcome` with a
  `sandbox` key, then get, preview and delete the stored document. The new
  `Integration` workflow runs them nightly and on demand when the
  `POLI_PAGE_API_KEY` secret is set, and logs a skip otherwise. The tests
  skip on a key that is not `pp_sandbox_…`, and the workflow fails on one.

## [0.9.1] - 2026-06-22

### Fixed

- Wrap transport failures (DNS / connection / TLS) on the presigned-download
  path (`DownloadAsync` / `DownloadStreamAsync`) in a typed
  `PoliPageDownloadException` (code `download_failed`) instead of leaking a raw
  `HttpRequestException`. Caller cancellation is still propagated unchanged.

## [0.9.0] - 2026-06-20

First public release of the Poli Page .NET SDK. Targets `net8.0` and
`net10.0`. Behaviour parity with `@poli-page/sdk@1.0` (see
[MIGRATION.md](MIGRATION.md#090) for the parity checklist).

### Added

- `PoliPageClient` constructed via `new PoliPageClient(PoliPageClientOptions)`.
- `PoliPageClientOptions` with `ApiKey`, `BaseUrl`, `MaxRetries`,
  `RetryDelay`, `RequestTimeout`, `HttpClient`, `DownloadHttpClient`,
  `Logger`, `OnRetry`, `OnError`.
- Per-call `RequestOptions` with `IdempotencyKey`, `RequestTimeout`,
  `Headers`.
- `services.AddPoliPage(...)` extension for DI; registers `PoliPageClient`
  as a singleton with a named `IHttpClientFactory`-provided `HttpClient`.
- Render namespace: `Render.PdfAsync`, `Render.PdfStreamAsync`,
  `Render.PreviewAsync`, `Render.DocumentAsync`.
- Documents namespace: `Documents.GetAsync`, `Documents.PreviewAsync`,
  `Documents.ThumbnailsAsync`, `Documents.DeleteAsync`.
- `DocumentDescriptor.DownloadPdfAsync(CancellationToken)` using the
  parent client's `HttpClient` (no auth, no retry).
- `PoliPageClient.RenderToFileAsync(input, path, …)` — streams the PDF
  to disk via `Render.PdfStreamAsync` + `Stream.CopyToAsync`.
- Sealed `RenderInput` base type satisfied by `ProjectModeInput` and
  `InlineModeInput` only — `PdfAsync` / `PdfStreamAsync` /
  `DocumentAsync` enforce project-mode-only at compile time.
- Exception hierarchy rooted at `PoliPageException` with subclasses
  `PoliPageAuthException`, `PoliPageNotFoundException`,
  `PoliPageGoneException`, `PoliPageValidationException`,
  `PoliPageRateLimitException`, `PoliPagePaymentRequiredException`,
  `PoliPageNetworkException`, `PoliPageDownloadException`. Each carries
  `Code`, `StatusCode`, `Message`, `RequestId`.
- `PoliPageErrorCode` static class with code constants matching the
  spec (`Unauthorized`, `Forbidden`, `NotFound`, `VersionNotFound`,
  `DocumentNotFound`, `Gone`, `Validation`, `RateLimit`, `Timeout`,
  `Network`, `DownloadFailed`, `PaymentRequired`,
  `OrganizationCancelled`, `OrganizationPurged`, `QuotaExceeded`,
  `OverageCapExceeded`, `InvalidVersionFormat`, `VersionRequired`,
  `InvalidVersionForKeyEnv`, `StorageRequired`).
- Retry loop: exponential backoff with jitter `[0.5, 1.5)`,
  `Retry-After` honoured up to 30s, cancellable mid-flight via
  `CancellationToken`.
- `Microsoft.Extensions.Logging` integration via
  `PoliPageClientOptions.Logger` — DEBUG/attempt, WARN/retry,
  ERROR/terminal. `Authorization` header never logged.
- `Thumbnail` exposes the canonical wire fields used by every other
  Poli Page SDK (Node, Python, Ruby, Rust, Go, Java, PHP): `Page`
  (`page`), `ContentType` (`contentType`, a MIME type such as
  `image/png`), and `Data` (`data`).
- Runnable sample at `samples/Demo/` exercising every public method
  against the real API. First-run prompts for a `pp_test_*` key and
  persists to `.env`; subsequent runs are silent.

### Build & supply chain

- Targets: `net8.0` (LTS) and `net10.0` (LTS). `netstandard2.0` is not
  targeted for now.
- Zero non-Microsoft runtime dependencies — all runtime references are
  Microsoft / BCL-adjacent: `Microsoft.Extensions.Logging.Abstractions`,
  `Microsoft.Extensions.Options`, `Microsoft.Extensions.Http`,
  `Microsoft.Extensions.DependencyInjection.Abstractions`, and
  `System.Diagnostics.DiagnosticSource`.
- `<Nullable>enable</Nullable>` + `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- `.editorconfig` enforced; `dotnet format --verify-no-changes` in CI.
- Roslyn analyzers: `Microsoft.CodeAnalysis.NetAnalyzers`,
  `Meziantou.Analyzer`, `Roslynator.Analyzers`.
- Deterministic build, embedded symbols (PDBs inside the assembly), and
  Source Link via `Microsoft.SourceLink.GitHub`.

[Unreleased]: https://github.com/poli-page/sdk-csharp/compare/v0.19.0...HEAD
[0.19.0]: https://github.com/poli-page/sdk-csharp/compare/v0.18.0...v0.19.0
[0.18.0]: https://github.com/poli-page/sdk-csharp/compare/v0.17.0...v0.18.0
[0.17.0]: https://github.com/poli-page/sdk-csharp/compare/v0.15.0...v0.17.0
[0.15.0]: https://github.com/poli-page/sdk-csharp/compare/v0.13.0...v0.15.0
[0.13.0]: https://github.com/poli-page/sdk-csharp/compare/v0.11.0...v0.13.0
[0.11.0]: https://github.com/poli-page/sdk-csharp/compare/v0.10.0...v0.11.0
[0.10.0]: https://github.com/poli-page/sdk-csharp/compare/v0.9.1...v0.10.0
[0.9.1]: https://github.com/poli-page/sdk-csharp/compare/v0.9.0...v0.9.1
[0.9.0]: https://github.com/poli-page/sdk-csharp/releases/tag/v0.9.0
