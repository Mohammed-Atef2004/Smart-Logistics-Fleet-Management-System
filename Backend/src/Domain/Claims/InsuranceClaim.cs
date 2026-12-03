using Domain.Claims.Enums;
using Domain.Claims.Errors;
using Domain.Claims.Events;
using Domain.Claims.Rules;
using Domain.Claims.ValueObjects;
using Domain.SharedKernel;

namespace Domain.Claims;

public sealed class InsuranceClaim : AggregateRoot<ClaimId>
{
    public const int MaxDescriptionLength = 1000;
    public const int MaxRejectionReasonLength = 500;

    private readonly List<ClaimItem> _items = new();
    public IReadOnlyList<ClaimItem> Items => _items.AsReadOnly();

    public ClaimNumber ClaimNumber { get; private set; } = default!;
    public Guid ShipmentId { get; private set; }
    public Guid CustomerId { get; private set; }
    public ClaimStatus Status { get; private set; }
    public ClaimAmount ClaimAmount { get; private set; } = default!;
    public ClaimAmount? ApprovedAmount { get; private set; }
    public string Description { get; private set; } = default!;
    public ClaimDocument? SupportingDocument { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }

    private InsuranceClaim() { } // EF Core

    private InsuranceClaim(
        ClaimId id,
        Guid shipmentId,
        Guid customerId,
        ClaimAmount amount,
        string description)
        : base(id)
    {
        ClaimNumber = ClaimNumber.Generate();
        ShipmentId = shipmentId;
        CustomerId = customerId;
        ClaimAmount = amount;
        Description = description;
        Status = ClaimStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
    }

    // ==================== Factory ====================

    public static Result<InsuranceClaim> Submit(
        Guid shipmentId,
        Guid customerId,
        ClaimAmount amount,
        string description,
        ClaimDocument? document = null)
    {
        if (shipmentId == Guid.Empty || customerId == Guid.Empty)
            return Result<InsuranceClaim>.Failure(ClaimErrors.InvalidReference);

        var normalizedDescription = description?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedDescription))
            return Result<InsuranceClaim>.Failure(ClaimErrors.EmptyDescription);

        if (normalizedDescription.Length > MaxDescriptionLength)
            return Result<InsuranceClaim>.Failure(ClaimErrors.DescriptionTooLong);

        if (amount is null || !amount.IsPositive())
            return Result<InsuranceClaim>.Failure(ClaimErrors.InvalidAmount);

        if (document is not null && document.ExceedsMaxSize())
            return Result<InsuranceClaim>.Failure(ClaimErrors.DocumentTooLarge);

        var claim = new InsuranceClaim(
            new ClaimId(Guid.NewGuid()),
            shipmentId,
            customerId,
            amount,
            normalizedDescription);

        claim.SupportingDocument = document;
        claim.AddDomainEvent(new ClaimSubmittedEvent(claim.Id, shipmentId, customerId, amount));

        return Result<InsuranceClaim>.Success(claim);
    }

    // ==================== Business Methods ====================

    public Result AddItem(string description, ClaimAmount unitValue, int quantity)
    {
        var editable = CheckRule(new ClaimMustBeEditableRule(Status));
        if (editable.IsFailure)
            return editable;

        if (unitValue is not null && !unitValue.HasSameCurrencyAs(ClaimAmount))
            return Result.Failure(ClaimErrors.CurrencyMismatch);

        var itemResult = ClaimItem.Create(description, unitValue, quantity);
        if (itemResult.IsFailure)
            return Result.Failure(itemResult.Error);

        _items.Add(itemResult.Value);
        Touch();

        AddDomainEvent(new ClaimItemAddedEvent(Id, itemResult.Value.Description));

        return Result.Success();
    }

    public Result AttachDocument(ClaimDocument document)
    {
        var editable = CheckRule(new ClaimMustBeEditableRule(Status));
        if (editable.IsFailure)
            return editable;

        if (document is null || document.ExceedsMaxSize())
            return Result.Failure(ClaimErrors.InvalidDocument);

        SupportingDocument = document;
        Touch();

        return Result.Success();
    }

    public Result StartReview()
    {
        var submitted = CheckRule(new ClaimMustBeSubmittedRule(Status));
        if (submitted.IsFailure)
            return submitted;

        Status = ClaimStatus.UnderReview;
        ReviewedAt = DateTime.UtcNow;
        Touch();

        AddDomainEvent(new ClaimReviewStartedEvent(Id));

        return Result.Success();
    }

    public Result Approve(ClaimAmount approvedAmount)
    {
        var underReview = CheckRule(new ClaimMustBeUnderReviewRule(Status));
        if (underReview.IsFailure)
            return underReview;

        if (approvedAmount is null || !approvedAmount.IsPositive())
            return Result.Failure(ClaimErrors.InvalidAmount);

        if (!approvedAmount.HasSameCurrencyAs(ClaimAmount))
            return Result.Failure(ClaimErrors.CurrencyMismatch);

        var withinLimit = CheckRule(
            new ApprovedAmountCannotExceedClaimAmountRule(approvedAmount, ClaimAmount));
        if (withinLimit.IsFailure)
            return withinLimit;

        ApprovedAmount = approvedAmount;
        Status = ClaimStatus.Approved;
        ReviewedAt = DateTime.UtcNow;
        Touch();

        AddDomainEvent(new ClaimApprovedEvent(Id, CustomerId, approvedAmount));

        return Result.Success();
    }

    public Result Reject(string reason)
    {
        var underReview = CheckRule(new ClaimMustBeUnderReviewRule(Status));
        if (underReview.IsFailure)
            return underReview;

        var normalizedReason = reason?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedReason))
            return Result.Failure(ClaimErrors.EmptyRejectionReason);

        if (normalizedReason.Length > MaxRejectionReasonLength)
            return Result.Failure(ClaimErrors.RejectionReasonTooLong);

        RejectionReason = normalizedReason;
        Status = ClaimStatus.Rejected;
        ReviewedAt = DateTime.UtcNow;
        Touch();

        AddDomainEvent(new ClaimRejectedEvent(Id, CustomerId, normalizedReason));

        return Result.Success();
    }

    public Result ProcessPayment()
    {
        var approved = CheckRule(new ClaimMustBeApprovedRule(Status));
        if (approved.IsFailure)
            return approved;

        if (ApprovedAmount is null)
            return Result.Failure(ClaimErrors.InvalidAmount);

        Status = ClaimStatus.PaymentProcessed;
        ProcessedAt = DateTime.UtcNow;
        Touch();

        AddDomainEvent(new ClaimPaymentProcessedEvent(Id, CustomerId, ApprovedAmount));

        return Result.Success();
    }

    public Result Close()
    {
        var closable = CheckRule(new ClaimCanBeClosedRule(Status));
        if (closable.IsFailure)
            return closable;

        Status = ClaimStatus.Closed;
        Touch();

        AddDomainEvent(new ClaimClosedEvent(Id));

        return Result.Success();
    }

    // ==================== Helpers ====================

    public bool IsPending() =>
        Status is ClaimStatus.Submitted or ClaimStatus.UnderReview;

    public bool IsResolved() =>
        Status is ClaimStatus.Rejected or ClaimStatus.PaymentProcessed or ClaimStatus.Closed;

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
