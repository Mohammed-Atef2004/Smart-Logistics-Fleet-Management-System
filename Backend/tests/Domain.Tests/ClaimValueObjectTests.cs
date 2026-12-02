using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using FluentAssertions;

namespace Domain.Tests.Claims;

/// <summary>
/// Result-returning validation paths used by the application layer, so bad API
/// input becomes a domain failure instead of an unhandled exception.
/// </summary>
public class ClaimValueObjectTests
{
    // ───────────────────────── ClaimAmount ─────────────────────────

    [Fact]
    public void TryCreate_Valid_Should_NormalizeCurrency()
    {
        var result = ClaimAmount.TryCreate(100, "  usd  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(100);
        result.Value.Currency.Should().Be("USD");
    }

    [Fact]
    public void TryCreate_NegativeValue_Should_Fail()
    {
        var result = ClaimAmount.TryCreate(-1, "USD");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidAmount);
    }

    [Fact]
    public void TryCreate_EmptyCurrency_Should_Fail()
    {
        var result = ClaimAmount.TryCreate(100, "  ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidCurrency);
    }

    [Fact]
    public void TryCreate_TooLongCurrency_Should_Fail()
    {
        var result = ClaimAmount.TryCreate(100, "USDD");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidCurrency);
    }

    // ───────────────────────── ClaimDocument ─────────────────────────

    [Fact]
    public void Document_Create_Valid_Should_TrimFields()
    {
        var result = ClaimDocument.Create(
            "  invoice.pdf  ", "  https://files/invoice.pdf  ", "  application/pdf  ", 1024);

        result.IsSuccess.Should().BeTrue();
        result.Value.FileName.Should().Be("invoice.pdf");
        result.Value.FileUrl.Should().Be("https://files/invoice.pdf");
        result.Value.ContentType.Should().Be("application/pdf");
    }

    [Fact]
    public void Document_Create_MissingFields_Should_Fail()
    {
        var result = ClaimDocument.Create("invoice.pdf", "  ", "application/pdf", 1024);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidDocument);
    }

    [Fact]
    public void Document_Create_NonPositiveSize_Should_Fail()
    {
        var result = ClaimDocument.Create(
            "invoice.pdf", "https://files/invoice.pdf", "application/pdf", 0);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidDocument);
    }

    [Fact]
    public void Document_Create_TooLarge_Should_Fail()
    {
        var result = ClaimDocument.Create(
            "invoice.pdf", "https://files/invoice.pdf", "application/pdf",
            ClaimDocument.MaxSizeBytes + 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.DocumentTooLarge);
    }
}
