using Domain.SharedKernel;
using Microsoft.AspNetCore.Http;

namespace API.Errors;

/// <summary>
/// Maps a domain <see cref="Error"/> to the HTTP status code it should produce.
///
/// HTTP semantics deliberately live in the API layer: the domain only knows
/// that an operation failed and why (<see cref="Error.Code"/> /
/// <see cref="Error.Message"/>). Adding a status to <see cref="Error"/> would
/// push a transport concern into the shared kernel and change record equality,
/// which the domain tests rely on.
///
/// Codes with an unambiguous meaning are inferred from their shape
/// (<c>*.NotFound</c>, <c>*Already*</c>, ...). The rare codes whose HTTP
/// meaning cannot be inferred are listed explicitly. Unknown codes fall back
/// to <c>400 Bad Request</c>, which is always safe for a business-rule failure
/// and never misclassifies an unexpected exception as a client error (those are
/// handled by the exception handler, not by this mapper).
/// </summary>
public static class ErrorStatusMapper
{
    private const int DefaultStatusCode = StatusCodes.Status400BadRequest;

    private static readonly IReadOnlyDictionary<string, int> ExplicitStatuses =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            // ── Authentication / account state ────────────────────────────
            ["User.InvalidCredentials"] = StatusCodes.Status401Unauthorized,
            ["User.NotAuthenticated"] = StatusCodes.Status401Unauthorized,
            // Wrong code during the login 2FA step is a failed authentication.
            ["User.Security.InvalidLoginCode"] = StatusCodes.Status401Unauthorized,
            // An unknown/expired/rotated refresh token forces a fresh sign-in.
            ["User.Security.InvalidRefreshToken"] = StatusCodes.Status401Unauthorized,
            ["Auth.TokenRevoked"] = StatusCodes.Status401Unauthorized,
            ["Auth.Unauthorized"] = StatusCodes.Status401Unauthorized,
            ["Auth.Forbidden"] = StatusCodes.Status403Forbidden,
            ["Http.MethodNotAllowed"] = StatusCodes.Status405MethodNotAllowed,
            ["Http.NotAcceptable"] = StatusCodes.Status406NotAcceptable,
            ["Http.UnsupportedMediaType"] = StatusCodes.Status415UnsupportedMediaType,
            ["Http.Error"] = StatusCodes.Status500InternalServerError,
            ["User.EmailNotConfirmed"] = StatusCodes.Status403Forbidden,
            ["User.Deactivated"] = StatusCodes.Status403Forbidden,
            ["User.AccountDeleted"] = StatusCodes.Status403Forbidden,
            ["User.Security.AccountLocked"] = StatusCodes.Status403Forbidden,
            ["User.CannotDeleteSuperAdmin"] = StatusCodes.Status403Forbidden,
            ["User.CannotDeactivateSuperAdmin"] = StatusCodes.Status403Forbidden,
            ["User.CannotAssignSuperAdminRole"] = StatusCodes.Status403Forbidden,

            // ── Bad input in authenticated (body-supplied) re-auth ───────
            // Not 401: the bearer token is valid, only a body value is wrong.
            ["User.InvalidCurrentPassword"] = StatusCodes.Status400BadRequest,
            ["User.Security.InvalidTotpCode"] = StatusCodes.Status400BadRequest,
            ["User.Security.InvalidEmailToken"] = StatusCodes.Status400BadRequest,
            ["User.Security.PasswordAlreadyUsed"] = StatusCodes.Status400BadRequest,
            ["User.Token.Invalid"] = StatusCodes.Status400BadRequest,
            ["Identity.Error"] = StatusCodes.Status400BadRequest,

            // ── Account/state conflicts ──────────────────────────────────
            ["User.Security.TwoFactorNotEnabled"] = StatusCodes.Status409Conflict,
            ["User.Security.TwoFactorCodeRequired"] = StatusCodes.Status400BadRequest,

            // ── Not found (codes that do not end with ".NotFound") ────────
            ["Maintenance.ScheduleNotFound"] = StatusCodes.Status404NotFound,
            ["Shipment.PackageNotFound"] = StatusCodes.Status404NotFound,

            // ── State / business-rule conflicts ──────────────────────────
            ["Driver.NotActive"] = StatusCodes.Status409Conflict,
            ["Driver.NotSuspended"] = StatusCodes.Status409Conflict,
            ["Driver.NotInShift"] = StatusCodes.Status409Conflict,
            ["Shipment.NotEditable"] = StatusCodes.Status409Conflict,
            ["Shipment.InvalidStatusTransition"] = StatusCodes.Status409Conflict,
            ["Shipment.NoPackages"] = StatusCodes.Status409Conflict,
            ["Vehicle.NotAvailable"] = StatusCodes.Status409Conflict,
            ["Vehicle.InvalidStatusTransition"] = StatusCodes.Status409Conflict,
            ["InventoryItem.NotAssignedToLocation"] = StatusCodes.Status409Conflict,
            ["StorageLocation.ItemNotAssigned"] = StatusCodes.Status409Conflict,
            ["Invoice.NotDraft"] = StatusCodes.Status409Conflict,
            ["Invoice.Paid"] = StatusCodes.Status409Conflict,
            ["Invoice.NotIssued"] = StatusCodes.Status409Conflict,
            ["Payment.NotPending"] = StatusCodes.Status409Conflict,
            ["Payment.CannotRefund"] = StatusCodes.Status409Conflict,
            ["StockLevel.InsufficientStock"] = StatusCodes.Status409Conflict,
            ["Capacity.InsufficientCapacity"] = StatusCodes.Status409Conflict,
            ["Claim.Status"] = StatusCodes.Status409Conflict,
            ["Claim.ApprovedAmount"] = StatusCodes.Status409Conflict,

            // ── Upstream / infrastructure failures ────────────────────────
            ["Email.SendFailed"] = StatusCodes.Status503ServiceUnavailable,
            ["Email.RemoteServiceError"] = StatusCodes.Status503ServiceUnavailable,
            ["Payment.Failed"] = StatusCodes.Status502BadGateway,
            ["Ai.NotConfigured"] = StatusCodes.Status503ServiceUnavailable,
            ["Ai.AuthenticationFailed"] = StatusCodes.Status503ServiceUnavailable,
            ["Ai.UpstreamFailure"] = StatusCodes.Status502BadGateway,
            ["Ai.InvalidResponse"] = StatusCodes.Status502BadGateway,
            ["Ai.Timeout"] = StatusCodes.Status504GatewayTimeout,
            ["Ai.RateLimited"] = StatusCodes.Status429TooManyRequests,
            ["Ai.UnsupportedDocument"] = StatusCodes.Status415UnsupportedMediaType,
            ["Ai.DocumentTooLarge"] = StatusCodes.Status413PayloadTooLarge,
            ["Ai.InvalidQuestion"] = StatusCodes.Status400BadRequest,

            // ── Internal invariant violations ─────────────────────────────
            ["User.InvalidIdentityReference"] = StatusCodes.Status500InternalServerError,
            ["User.Security.TokenGenerationFailed"] = StatusCodes.Status500InternalServerError,
        };

    /// <summary>Resolves the HTTP status for a domain error.</summary>
    public static int GetStatusCode(Error? error)
    {
        if (error is null || string.IsNullOrWhiteSpace(error.Code))
            return DefaultStatusCode;

        if (ExplicitStatuses.TryGetValue(error.Code, out var explicitStatus))
            return explicitStatus;

        return InferFromCode(error.Code);
    }

    private static int InferFromCode(string code)
    {
        if (code.EndsWith(".NotFound", StringComparison.Ordinal))
            return StatusCodes.Status404NotFound;

        // Unauthorized (401) and Forbidden (403) are distinct: the first means
        // "not authenticated / credentials rejected", the second means
        // "authenticated but not allowed". Codes that mention either word must
        // keep that meaning instead of collapsing into 403.
        if (code.Contains("Unauthorized", StringComparison.Ordinal))
            return StatusCodes.Status401Unauthorized;

        if (code.Contains("Forbidden", StringComparison.Ordinal))
            return StatusCodes.Status403Forbidden;

        if (code.Contains("Already", StringComparison.Ordinal) ||
            code.Contains("Duplicate", StringComparison.Ordinal) ||
            code.Contains("MustBeUnique", StringComparison.Ordinal) ||
            code.Contains("Cannot", StringComparison.Ordinal) ||
            code.Contains("Conflict", StringComparison.Ordinal) ||
            code.Contains("Overlap", StringComparison.Ordinal) ||
            code.Contains("Insufficient", StringComparison.Ordinal) ||
            code.Contains("Exceeds", StringComparison.Ordinal) ||
            code.Contains("Inactive", StringComparison.Ordinal) ||
            code.Contains("Terminated", StringComparison.Ordinal) ||
            code.Contains("HasAssignedItems", StringComparison.Ordinal))
            return StatusCodes.Status409Conflict;

        return DefaultStatusCode;
    }
}
