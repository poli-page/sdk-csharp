namespace PoliPage;

/// <summary>
/// Known error codes: the codes the Poli Page API returns in its JSON error
/// body, plus the codes the SDK raises itself.
/// Use these constants instead of raw strings to guard against typos and to
/// keep your code legible when switching on <see cref="PoliPageException.Code"/>.
/// </summary>
/// <remarks>
/// The set is open: <see cref="PoliPageException.Code"/> carries any code the API
/// returns, verbatim, including codes added after this SDK version shipped.
/// </remarks>
public static class PoliPageErrorCode
{
    // ------------------------------------------------------------------ //
    // Authentication
    // ------------------------------------------------------------------ //

    /// <summary>No <c>Authorization</c> header was supplied (HTTP 401).</summary>
    public const string MissingApiKey = "MISSING_API_KEY";

    /// <summary>
    /// The supplied API key is not recognised, or has been revoked, or its environment was deleted,
    /// or its service account was disabled or deleted (HTTP 401).
    /// </summary>
    public const string InvalidApiKey = "INVALID_API_KEY";

    /// <summary>
    /// The API key's expiry has passed (HTTP 401). Not retried: create a new key in the
    /// dashboard and update <c>POLI_PAGE_API_KEY</c>.
    /// </summary>
    public const string ApiKeyExpired = "API_KEY_EXPIRED";

    // ------------------------------------------------------------------ //
    // Organisation and access
    // ------------------------------------------------------------------ //

    /// <summary>The API key does not have permission to perform this action (HTTP 403).</summary>
    public const string Forbidden = "FORBIDDEN";

    /// <summary>
    /// The API key is restricted to other projects than the one rendered (HTTP 403). Not
    /// retried: use a key that includes the project. Distinct from the playground's
    /// <c>400 PROJECT_NOT_ALLOWED</c>.
    /// </summary>
    public const string ProjectOutOfScope = "PROJECT_OUT_OF_SCOPE";

    /// <summary>
    /// The caller's role on a restricted project is below what the call needs (HTTP 403). Not
    /// retried: ask a maintainer of the project, or an owner or admin, for a higher role.
    /// </summary>
    public const string ProjectRoleRequired = "PROJECT_ROLE_REQUIRED";

    /// <summary>
    /// Project-level access needs the Pro plan or above (HTTP 403). Not retried.
    /// </summary>
    public const string ProjectAccessRequiresPro = "PROJECT_ACCESS_REQUIRES_PRO";

    /// <summary>The organisation's subscription has been cancelled.</summary>
    public const string OrganizationCancelled = "ORGANIZATION_CANCELLED";

    /// <summary>The organisation has been purged and all data removed.</summary>
    public const string OrganizationPurged = "ORGANIZATION_PURGED";

    /// <summary>
    /// The organisation is scheduled for deletion: every call with its API keys is refused,
    /// reads included, until the deletion is cancelled (HTTP 401). Not retried.
    /// </summary>
    public const string OrganizationDeletionScheduled = "ORGANIZATION_DELETION_SCHEDULED";

    /// <summary>
    /// The API key is a personal one and its owner's account is scheduled for deletion
    /// (HTTP 401). Not retried. Service account keys keep working.
    /// </summary>
    public const string AccountDeletionScheduled = "ACCOUNT_DELETION_SCHEDULED";

    /// <summary>The organisation is in its payment grace period (HTTP 403).</summary>
    public const string OrganizationPaymentGrace = "ORGANIZATION_PAYMENT_GRACE";

    /// <summary>The organisation is being migrated; retry later (HTTP 503).</summary>
    public const string OrganizationMigrating = "ORGANIZATION_MIGRATING";

    /// <summary>The environment is protected against this operation (HTTP 403).</summary>
    public const string EnvironmentProtected = "ENVIRONMENT_PROTECTED";

    /// <summary>Thumbnails are not available on the organisation's plan (HTTP 403).</summary>
    public const string ThumbnailsNotAvailable = "THUMBNAILS_NOT_AVAILABLE";

    // ------------------------------------------------------------------ //
    // Not found / gone
    // ------------------------------------------------------------------ //

    /// <summary>The requested resource does not exist (HTTP 404).</summary>
    public const string NotFound = "NOT_FOUND";

    /// <summary>The project does not exist (HTTP 404).</summary>
    public const string ProjectNotFound = "PROJECT_NOT_FOUND";

    /// <summary>
    /// The environment does not exist (HTTP 404). The render and preview routes declare it,
    /// although deleting an environment revokes its keys.
    /// </summary>
    public const string EnvironmentNotFound = "ENVIRONMENT_NOT_FOUND";

    /// <summary>The project has not been published to the API key's environment (HTTP 404).</summary>
    public const string ProjectNotInEnvironment = "PROJECT_NOT_IN_ENVIRONMENT";

    /// <summary>The template does not exist in the project (HTTP 404).</summary>
    public const string TemplateNotFound = "TEMPLATE_NOT_FOUND";

    /// <summary>The requested document does not exist (HTTP 404).</summary>
    public const string DocumentNotFound = "DOCUMENT_NOT_FOUND";

    /// <summary>The requested document has been deleted (HTTP 410).</summary>
    public const string DocumentGone = "DOCUMENT_GONE";

    /// <summary>
    /// The document has no recorded hash, so no proof can be issued for it (HTTP 404). Not
    /// retried.
    /// </summary>
    public const string ProofNotAvailable = "PROOF_NOT_AVAILABLE";

    // ------------------------------------------------------------------ //
    // Validation
    // ------------------------------------------------------------------ //

    /// <summary>One or more request parameters failed validation, or the body has an unknown field (HTTP 400).</summary>
    public const string ValidationError = "VALIDATION_ERROR";

    /// <summary>A required data field is missing from the request body.</summary>
    public const string MissingData = "MISSING_DATA";

    /// <summary>A template slug is required but was not provided.</summary>
    public const string MissingTemplateSlug = "MISSING_TEMPLATE_SLUG";

    /// <summary>A project identifier is required when rendering a document.</summary>
    public const string ProjectRequiredForDocument = "PROJECT_REQUIRED_FOR_DOCUMENT";

    /// <summary>The request does not match the API key's environment (HTTP 400).</summary>
    public const string EnvironmentMismatch = "ENVIRONMENT_MISMATCH";

    /// <summary>The render produced an empty document (HTTP 400).</summary>
    public const string EmptyDocument = "EMPTY_DOCUMENT";

    /// <summary>The template failed to render with the supplied data (HTTP 400).</summary>
    public const string TemplateError = "TEMPLATE_ERROR";

    /// <summary>
    /// The template, a partial or an SVG asset holds an injection attempt (HTTP 400); the
    /// message names it. Not retried.
    /// </summary>
    public const string TemplateUnsafe = "TEMPLATE_UNSAFE";

    /// <summary>
    /// A render, preview or thumbnails call needs a feature the API does not support
    /// (HTTP 422). Not retried.
    /// </summary>
    public const string UnsupportedFeature = "UNSUPPORTED_FEATURE";

    /// <summary>The render request body is too large (HTTP 413).</summary>
    public const string RenderBodyTooLarge = "RENDER_BODY_TOO_LARGE";

    /// <summary>The rendered document is too large (HTTP 413).</summary>
    public const string DocumentTooLarge = "DOCUMENT_TOO_LARGE";

    // ------------------------------------------------------------------ //
    // Rate limits and quotas (HTTP 429)
    // ------------------------------------------------------------------ //

    /// <summary>
    /// The account has exceeded its included usage quota for the billing period (HTTP 429).
    /// Not retried: it lasts until the monthly reset.
    /// </summary>
    public const string QuotaExceeded = "QUOTA_EXCEEDED";

    /// <summary>
    /// The account has exceeded the overage cap configured on the subscription (HTTP 429).
    /// Not retried: it lasts until the monthly reset.
    /// </summary>
    public const string OverageCapExceeded = "OVERAGE_CAP_EXCEEDED";

    /// <summary>Too many requests in a short period (HTTP 429).</summary>
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";

    // ------------------------------------------------------------------ //
    // Server
    // ------------------------------------------------------------------ //

    /// <summary>The API failed unexpectedly, or answered with a body that is not JSON.</summary>
    public const string InternalError = "INTERNAL_ERROR";

    /// <summary>
    /// The lookup of the organisation's storage failed (HTTP 500). Retried automatically like
    /// any other 5xx.
    /// </summary>
    public const string StorageError = "STORAGE_ERROR";

    /// <summary>
    /// A render or preview found the template but not its stored HTML (HTTP 500). Retried
    /// automatically like any other 5xx.
    /// </summary>
    public const string TemplateHtmlMissing = "TEMPLATE_HTML_MISSING";

    /// <summary>
    /// The organisation's own storage bucket refuses access (HTTP 502). Not retried: it
    /// lasts until the bucket access is restored.
    /// </summary>
    public const string StorageAccessDenied = "STORAGE_ACCESS_DENIED";

    /// <summary>
    /// A publish is in progress for this project and environment (HTTP 503, with
    /// <c>Retry-After</c>). Retried automatically like any other 5xx.
    /// </summary>
    public const string PublishInProgress = "PUBLISH_IN_PROGRESS";

    /// <summary>The render did not finish in time (HTTP 504).</summary>
    public const string RenderTimeout = "RENDER_TIMEOUT";

    /// <summary>
    /// The API cannot sign proofs right now (HTTP 503). Retried automatically like any other 5xx.
    /// </summary>
    public const string ProofSigningUnavailable = "PROOF_SIGNING_UNAVAILABLE";

    // ------------------------------------------------------------------ //
    // SDK codes (raised by the SDK, not returned by the API)
    // ------------------------------------------------------------------ //

    /// <summary>The options or parameters passed to the SDK call are invalid.</summary>
    public const string InvalidOptions = "invalid_options";

    /// <summary>
    /// An attempt exceeded <see cref="PoliPageClientOptions.RequestTimeout"/> before its whole
    /// answer arrived. Retried.
    /// </summary>
    public const string Timeout = "timeout";

    /// <summary>A DNS, TCP, or TLS failure prevented the request from reaching the server.</summary>
    public const string NetworkError = "network_error";

    /// <summary>
    /// The caller cancelled the call through its <see cref="CancellationToken"/>. Never
    /// retried.
    /// </summary>
    public const string Aborted = "aborted";

    /// <summary>
    /// Downloading the PDF from its presigned URL failed: a non-2xx storage answer (its
    /// status is the storage's), no complete answer, or no answer within the timeout (no
    /// status). Never retried.
    /// </summary>
    public const string DownloadFailed = "DOWNLOAD_FAILED";

    /// <summary>
    /// The API answered a 2xx whose body is not JSON to a call that expects JSON, usually a
    /// page from a proxy or a captive portal between the SDK and the API. The exception keeps
    /// that 2xx as its status. Never retried.
    /// </summary>
    public const string InvalidResponse = "invalid_response";

    /// <summary>
    /// <see cref="PoliPageClient.RenderToFileAsync"/> could not write the file (creating its
    /// directory, opening, writing or moving it into place), or <see cref="Documents.VerifyFileAsync"/>
    /// could not read its input (missing, not a regular file, unreadable). No status, and no
    /// request is sent for a file that cannot be read; the file system error is the
    /// <see cref="Exception.InnerException"/>. Never retried.
    /// </summary>
    public const string IoError = "io_error";

    /// <summary>
    /// Fallback for SDK-internal errors that have no more specific code, such as a
    /// 2xx response with an empty body or an exception built without a code.
    /// </summary>
    internal const string Unknown = "UNKNOWN";
}
