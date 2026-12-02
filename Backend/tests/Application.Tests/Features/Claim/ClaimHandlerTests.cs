using Application.Features.Claims.Commands.ApproveClaim;
using Application.Features.Claims.Commands.ProcessClaimPayment;
using Application.Features.Claims.Commands.RejectClaim;
using Application.Features.Claims.Commands.StartClaimReview;
using Application.Features.Claims.Commands.SubmitClaim;
using Application.Tests.Fakes;
using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Claims;

/// <summary>
/// Handler-level tests for the Claims module: invalid input is turned into a
/// failure (never an exception), writes use the tracked read and persist, and
/// aggregate transition failures are propagated.
/// </summary>
public class ClaimHandlerTests
{
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();

    private readonly FakeClaimRepository _repo = new();
    private readonly FakeUnitOfWork _uow = new();

    private static InsuranceClaim NewClaim(decimal amount = 1000, string currency = "USD")
        => InsuranceClaim.Submit(
            ShipmentId,
            CustomerId,
            ClaimAmount.Of(amount, currency),
            "Damaged parcel").Value;

    private static InsuranceClaim UnderReviewClaim()
    {
        var claim = NewClaim();
        claim.StartReview();
        return claim;
    }

    private static SubmitClaimCommand ValidSubmitCommand()
        => new(
            ShipmentId,
            CustomerId,
            1000,
            "USD",
            "Damaged parcel",
            null, null, null, null);

    // ───────────────────────── Submit ─────────────────────────

    [Fact]
    public async Task Submit_Valid_Should_AddAndSave()
    {
        var handler = new SubmitClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(ValidSubmitCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.Added.Should().ContainSingle();
        _repo.Added[0].Status.Should().Be(ClaimStatus.Submitted);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Submit_NegativeAmount_Should_FailInsteadOfThrowing()
    {
        var handler = new SubmitClaimCommandHandler(_uow, _repo);
        var command = ValidSubmitCommand() with { Amount = -1 };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidAmount);
        _repo.Added.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Submit_EmptyCurrency_Should_FailInsteadOfThrowing()
    {
        var handler = new SubmitClaimCommandHandler(_uow, _repo);
        var command = ValidSubmitCommand() with { Currency = "  " };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidCurrency);
    }

    [Fact]
    public async Task Submit_PartialDocument_Should_Fail()
    {
        var handler = new SubmitClaimCommandHandler(_uow, _repo);
        var command = ValidSubmitCommand() with { DocumentFileName = "invoice.pdf" };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidDocument);
        _repo.Added.Should().BeEmpty();
    }

    [Fact]
    public async Task Submit_TooLargeDocument_Should_Fail()
    {
        var handler = new SubmitClaimCommandHandler(_uow, _repo);
        var command = ValidSubmitCommand() with
        {
            DocumentFileName = "invoice.pdf",
            DocumentFileUrl = "https://files/invoice.pdf",
            DocumentContentType = "application/pdf",
            DocumentFileSizeBytes = ClaimDocument.MaxSizeBytes + 1
        };

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.DocumentTooLarge);
    }

    // ───────────────────────── Approve ─────────────────────────

    [Fact]
    public async Task Approve_Valid_Should_UseTrackedRead_AndSave()
    {
        var claim = UnderReviewClaim();
        _repo.Seed(claim);
        var handler = new ApproveClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new ApproveClaimCommand(claim.Id.Value, 800, "USD"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.TrackedLookups.Should().Be(1);
        _repo.Updated.Should().ContainSingle();
        claim.Status.Should().Be(ClaimStatus.Approved);
        claim.ApprovedAmount!.Value.Should().Be(800);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Approve_NegativeAmount_Should_FailInsteadOfThrowing()
    {
        var claim = UnderReviewClaim();
        _repo.Seed(claim);
        var handler = new ApproveClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new ApproveClaimCommand(claim.Id.Value, -5, "USD"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.InvalidAmount);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Approve_MissingClaim_Should_ReturnNotFound()
    {
        var handler = new ApproveClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new ApproveClaimCommand(Guid.NewGuid(), 100, "USD"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.NotFound);
    }

    [Fact]
    public async Task Approve_CurrencyMismatch_Should_Fail()
    {
        var claim = UnderReviewClaim();
        _repo.Seed(claim);
        var handler = new ApproveClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new ApproveClaimCommand(claim.Id.Value, 500, "EGP"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ClaimErrors.CurrencyMismatch);
        claim.Status.Should().Be(ClaimStatus.UnderReview);
        _uow.SaveCount.Should().Be(0);
    }

    // ───────────────────────── Review / Reject ─────────────────────────

    [Fact]
    public async Task StartReview_Should_MoveToUnderReview_AndSave()
    {
        var claim = NewClaim();
        _repo.Seed(claim);
        var handler = new StartClaimReviewCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new StartClaimReviewCommand(claim.Id.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.UnderReview);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Reject_Should_MoveToRejected_AndSave()
    {
        var claim = UnderReviewClaim();
        _repo.Seed(claim);
        var handler = new RejectClaimCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new RejectClaimCommand(claim.Id.Value, "Missing evidence"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        claim.Status.Should().Be(ClaimStatus.Rejected);
        claim.RejectionReason.Should().Be("Missing evidence");
        _uow.SaveCount.Should().Be(1);
    }

    // ───────────────────────── Payment ─────────────────────────

    [Fact]
    public async Task ProcessPayment_WhenNotApproved_Should_PropagateStatusRule()
    {
        var claim = UnderReviewClaim();
        _repo.Seed(claim);
        var handler = new ProcessClaimPaymentCommandHandler(_uow, _repo);

        var result = await handler.Handle(
            new ProcessClaimPaymentCommand(claim.Id.Value), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Claim.Status");
        claim.Status.Should().Be(ClaimStatus.UnderReview);
        _uow.SaveCount.Should().Be(0);
    }
}
