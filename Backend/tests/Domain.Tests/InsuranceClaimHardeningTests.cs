using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using FluentAssertions;

namespace Domain.Tests.Claims;

/// <summary>
/// Guards added while hardening the InsuranceClaim aggregate: every CheckRule
/// result is now propagated, descriptions/reasons are trimmed and bounded, and
/// amounts/documents are validated before they reach the aggregate.
/// </summary>
public class InsuranceClaimHardeningTests
{
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();

    private static InsuranceClaim NewClaim(decimal amount = 1000, string currency = "USD")
        => InsuranceClaim.Submit(
            ShipmentId,
            CustomerId,
            ClaimAmount.Of(amount, currency),
            "Damaged parcel").Value;

    private static InsuranceClaim UnderReviewClaim()
    {
        var claim = NewClaim();
        claim.StartReview().IsSuccess.Should().BeTrue();
        return claim;
    }

    private static InsuranceClaim ApprovedClaim(decimal claimed = 1000, decimal approved = 1000)
    {
        var claim = UnderReviewClaim();
        claim.Approve(ClaimAmount.Of(approved, "USD")).IsSuccess.Should().BeTrue();
        return claim;
    }

    // ───────────────────────── Submit ─────────────────────────

    [Fact]
    public void Submit_Valid_Should_CreateSubmittedClaim_AndTrimDescription()
    {
        var result = InsuranceClaim.Submit(
            ShipmentId,
            CustomerId,
            ClaimAmount.Of(1000, "usd"),
            "  Damaged parcel  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(ClaimStatus.Submitted);
        result.Value.Description.Should().Be("Damaged parcel");
        result.Value.ClaimAmount.Currency.Should().Be("USD");
        result.Value.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Submit_EmptyDescription_Should_Fail()
    {
        var result = InsuranceClaim.Submit(
            ShipmentId, CustomerId, ClaimAmount.Of(100, "USD"), "   ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.EmptyDescription);
    }

    [Fact]
    public void Submit_TooLongDescription_Should_Fail()
    {
        var result = InsuranceClaim.Submit(
            ShipmentId,
            CustomerId,
            ClaimAmount.Of(100, "USD"),
            new string('D', InsuranceClaim.MaxDescriptionLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.DescriptionTooLong);
    }

    [Fact]
    public void Submit_WithEmptyReference_Should_Fail()
    {
        var result = InsuranceClaim.Submit(
            Guid.Empty, CustomerId, ClaimAmount.Of(100, "USD"), "Damaged");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidReference);
    }

    [Fact]
    public void Submit_WithTooLargeDocument_Should_Fail()
    {
        var document = new ClaimDocument(
            "invoice.pdf", "https://files/invoice.pdf", "application/pdf",
            ClaimDocument.MaxSizeBytes + 1, DateTime.UtcNow);

        var result = InsuranceClaim.Submit(
            ShipmentId, CustomerId, ClaimAmount.Of(100, "USD"), "Damaged", document);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.DocumentTooLarge);
    }

    // ───────────────────────── AddItem ─────────────────────────

    [Fact]
    public void AddItem_Should_Add_When_Editable()
    {
        var claim = NewClaim();

        var result = claim.AddItem("  Screen  ", ClaimAmount.Of(200, "USD"), 2);

        result.IsSuccess.Should().BeTrue();
        claim.Items.Should().ContainSingle();
        claim.Items[0].Description.Should().Be("Screen");
        claim.Items[0].TotalValue.Value.Should().Be(400);
    }

    [Fact]
    public void AddItem_WhenNotEditable_Should_PropagateStatusRule()
    {
        var claim = ApprovedClaim();

        var result = claim.AddItem("Screen", ClaimAmount.Of(200, "USD"), 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
        claim.Items.Should().BeEmpty();
    }

    [Fact]
    public void AddItem_WithDifferentCurrency_Should_Fail()
    {
        var claim = NewClaim(currency: "USD");

        var result = claim.AddItem("Screen", ClaimAmount.Of(200, "EGP"), 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.CurrencyMismatch);
        claim.Items.Should().BeEmpty();
    }

    [Fact]
    public void AddItem_WithNonPositiveUnitValue_Should_Fail()
    {
        var claim = NewClaim();

        var result = claim.AddItem("Screen", ClaimAmount.Of(0, "USD"), 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidAmount);
    }

    [Fact]
    public void AddItem_WithInvalidQuantity_Should_Fail()
    {
        var claim = NewClaim();

        var result = claim.AddItem("Screen", ClaimAmount.Of(100, "USD"), 0);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidItemQuantity);
    }

    // ───────────────────────── Review ─────────────────────────

    [Fact]
    public void StartReview_FromSubmitted_Should_MoveToUnderReview()
    {
        var claim = NewClaim();

        var result = claim.StartReview();

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.UnderReview);
        claim.ReviewedAt.Should().NotBeNull();
    }

    [Fact]
    public void StartReview_Twice_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.StartReview();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
    }

    // ───────────────────────── Approve ─────────────────────────

    [Fact]
    public void Approve_Valid_Should_MoveToApproved()
    {
        var claim = UnderReviewClaim();

        var result = claim.Approve(ClaimAmount.Of(800, "USD"));

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.Approved);
        claim.ApprovedAmount!.Value.Should().Be(800);
    }

    [Fact]
    public void Approve_AboveClaimedAmount_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.Approve(ClaimAmount.Of(1000.01m, "USD"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.ApprovedAmount");
        claim.Status.Should().Be(ClaimStatus.UnderReview);
    }

    [Fact]
    public void Approve_WithDifferentCurrency_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.Approve(ClaimAmount.Of(500, "EGP"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.CurrencyMismatch);
        claim.Status.Should().Be(ClaimStatus.UnderReview);
    }

    [Fact]
    public void Approve_WithZeroAmount_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.Approve(ClaimAmount.Of(0, "USD"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidAmount);
    }

    [Fact]
    public void Approve_WhenNotUnderReview_Should_PropagateStatusRule()
    {
        var claim = NewClaim();

        var result = claim.Approve(ClaimAmount.Of(500, "USD"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
    }

    // ───────────────────────── Reject ─────────────────────────

    [Fact]
    public void Reject_Valid_Should_TrimReason_AndMoveToRejected()
    {
        var claim = UnderReviewClaim();

        var result = claim.Reject("  Missing evidence  ");

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.Rejected);
        claim.RejectionReason.Should().Be("Missing evidence");
    }

    [Fact]
    public void Reject_EmptyReason_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.Reject("   ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.EmptyRejectionReason);
        claim.Status.Should().Be(ClaimStatus.UnderReview);
    }

    [Fact]
    public void Reject_TooLongReason_Should_Fail()
    {
        var claim = UnderReviewClaim();

        var result = claim.Reject(new string('R', InsuranceClaim.MaxRejectionReasonLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.RejectionReasonTooLong);
    }

    // ───────────────────────── Payment / Close ─────────────────────────

    [Fact]
    public void ProcessPayment_Approved_Should_MoveToPaymentProcessed()
    {
        var claim = ApprovedClaim();

        var result = claim.ProcessPayment();

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.PaymentProcessed);
        claim.ProcessedAt.Should().NotBeNull();
    }

    [Fact]
    public void ProcessPayment_WhenNotApproved_Should_PropagateStatusRule()
    {
        var claim = UnderReviewClaim();

        var result = claim.ProcessPayment();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
    }

    [Fact]
    public void Close_Rejected_Should_MoveToClosed()
    {
        var claim = UnderReviewClaim();
        claim.Reject("Missing evidence");

        var result = claim.Close();

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.Closed);
    }

    [Fact]
    public void Close_WhenSubmitted_Should_Fail()
    {
        var claim = NewClaim();

        var result = claim.Close();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
    }
}
