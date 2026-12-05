namespace API.Exceptions;

/// <summary>
/// Stable <c>type</c> URIs used by the API error contract (RFC 9457).
/// Keeping them in one place makes the contract discoverable and lets clients
/// branch on a stable identifier instead of the HTTP status alone.
/// </summary>
public static class ProblemTypes
{
    private const string BaseUri = "https://slfms.example/errors/";

    public const string Validation = BaseUri + "validation";
    public const string BadRequest = BaseUri + "bad-request";
    public const string Unauthorized = BaseUri + "unauthorized";
    public const string Forbidden = BaseUri + "forbidden";
    public const string NotFound = BaseUri + "not-found";
    public const string MethodNotAllowed = BaseUri + "method-not-allowed";
    public const string NotAcceptable = BaseUri + "not-acceptable";
    public const string Conflict = BaseUri + "conflict";
    public const string UnsupportedMediaType = BaseUri + "unsupported-media-type";
    public const string TooManyRequests = BaseUri + "too-many-requests";
    public const string Timeout = BaseUri + "timeout";
    public const string ServiceUnavailable = BaseUri + "service-unavailable";
    public const string InternalServerError = BaseUri + "internal-server-error";

    /// <summary>
    /// Returns the stable type URI for an HTTP status. Every error response
    /// from the API uses one of these values, regardless of whether it was
    /// produced by a controller, the model binder, the status-code middleware,
    /// the blacklist middleware or the global exception handler.
    /// </summary>
    public static string ForStatus(int statusCode) => statusCode switch
    {
        400 => BadRequest,
        401 => Unauthorized,
        403 => Forbidden,
        404 => NotFound,
        405 => MethodNotAllowed,
        406 => NotAcceptable,
        409 => Conflict,
        415 => UnsupportedMediaType,
        429 => TooManyRequests,
        500 => InternalServerError,
        503 => ServiceUnavailable,
        504 => Timeout,
        // Unknown statuses still get a stable, unique identifier rather than a
        // misleading category.
        _ => BaseUri + statusCode,
    };

    /// <summary>Human-readable title for an HTTP status.</summary>
    public static string TitleFor(int statusCode) => statusCode switch
    {
        400 => "The request is invalid",
        401 => "Authentication is required",
        403 => "Access denied",
        404 => "Resource not found",
        405 => "The HTTP method is not allowed",
        406 => "The requested representation is not acceptable",
        409 => "The request conflicts with the current state",
        415 => "The media type is not supported",
        429 => "Too many requests",
        503 => "A required service is unavailable",
        504 => "The request timed out",
        _ => statusCode >= 500
            ? "An unexpected error occurred"
            : "The request could not be completed",
    };
}
