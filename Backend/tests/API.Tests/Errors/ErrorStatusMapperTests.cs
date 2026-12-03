using API.Errors;
using Domain.SharedKernel;
using FluentAssertions;

namespace API.Tests.Errors;

/// <summary>
/// Pins the code-to-status mapping. These are the cases where a wrong status
/// would make the error contract unreliable for clients.
/// </summary>
public class ErrorStatusMapperTests
{
    [Theory]
    // Not found
    [InlineData("Vehicle.NotFound", 404)]
    [InlineData("Driver.NotFound", 404)]
    [InlineData("Claim.NotFound", 404)]
    [InlineData("Shipment.PackageNotFound", 404)]
    [InlineData("Maintenance.ScheduleNotFound", 404)]
    // Conflict / state
    [InlineData("Driver.LicenseNumberAlreadyExists", 409)]
    [InlineData("Vehicle.PlateAlreadyExists", 409)]
    [InlineData("Shift.Overlap", 409)]
    [InlineData("Shipment.InvalidStatusTransition", 409)]
    [InlineData("Shipment.NoPackages", 409)]
    [InlineData("Invoice.Paid", 409)]
    [InlineData("Payment.AlreadyProcessed", 409)]
    [InlineData("Claim.Status", 409)]
    [InlineData("User.RoleAlreadyAssigned", 409)]
    [InlineData("InventoryItem.Inactive", 409)]
    // Authentication / authorization
    [InlineData("User.InvalidCredentials", 401)]
    [InlineData("User.NotAuthenticated", 401)]
    [InlineData("Auth.TokenRevoked", 401)]
    [InlineData("Auth.Unauthorized", 401)]
    [InlineData("Auth.Forbidden", 403)]
    [InlineData("User.Security.InvalidLoginCode", 401)]
    [InlineData("User.Deactivated", 403)]
    [InlineData("User.EmailNotConfirmed", 403)]
    [InlineData("User.CannotDeleteSuperAdmin", 403)]
    // Body-supplied re-authentication failures are 400, not 401
    [InlineData("User.InvalidCurrentPassword", 400)]
    [InlineData("User.Security.InvalidTotpCode", 400)]
    [InlineData("User.Security.PasswordAlreadyUsed", 400)]
    [InlineData("User.Security.TwoFactorCodeRequired", 400)]
    [InlineData("Identity.Error", 400)]
    // Account/state conflicts
    [InlineData("User.Security.TwoFactorNotEnabled", 409)]
    // Infrastructure
    [InlineData("Email.SendFailed", 503)]
    [InlineData("Email.RemoteServiceError", 503)]
    // AI provider
    [InlineData("Ai.NotConfigured", 503)]
    [InlineData("Ai.AuthenticationFailed", 503)]
    [InlineData("Ai.UpstreamFailure", 502)]
    [InlineData("Ai.InvalidResponse", 502)]
    [InlineData("Ai.Timeout", 504)]
    [InlineData("Ai.RateLimited", 429)]
    [InlineData("Ai.UnsupportedDocument", 415)]
    [InlineData("Ai.DocumentTooLarge", 413)]
    [InlineData("Ai.InvalidQuestion", 400)]
    // Internal
    [InlineData("User.InvalidIdentityReference", 500)]
    [InlineData("User.Security.TokenGenerationFailed", 500)]
    // Validation / bad request
    [InlineData("Vehicle.InvalidPlateNumber", 400)]
    [InlineData("Claim.EmptyDescription", 400)]
    [InlineData("Shift.InvalidDuration", 400)]
    [InlineData("User.Email.InvalidFormat", 400)]
    public void Maps_known_codes_to_the_expected_status(string code, int expected)
    {
        ErrorStatusMapper.GetStatusCode(new Error(code, "message"))
            .Should().Be(expected);
    }

    [Fact]
    public void Unknown_business_rule_code_defaults_to_400()
    {
        ErrorStatusMapper.GetStatusCode(new Error("Something.NewRule", "message"))
            .Should().Be(400);
    }

    [Fact]
    public void Missing_error_defaults_to_400()
    {
        ErrorStatusMapper.GetStatusCode(null).Should().Be(400);
        ErrorStatusMapper.GetStatusCode(new Error("", "")).Should().Be(400);
    }
}
