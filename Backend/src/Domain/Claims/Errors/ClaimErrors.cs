using Domain.SharedKernel;

namespace Domain.Claims.Errors;

/// <summary>
/// Single source of truth for claim errors. State/transition codes
/// (<c>Claim.Status</c>, <c>Claim.ApprovedAmount</c>, ...) are mapped to 409 by
/// the API; validation codes fall back to 400.
/// </summary>
public static class ClaimErrors
{
    public static readonly Error EmptyDescription =
        new("Claim.EmptyDescription", "Claim description is required.");

    public static readonly Error DescriptionTooLong =
        new("Claim.DescriptionTooLong", "Claim description cannot exceed 1000 characters.");

    public static readonly Error InvalidAmount =
        new("Claim.InvalidAmount", "Claim amount must be greater than zero.");

    public static readonly Error AmountOverflow =
        new("Claim.AmountOverflow", "The claim amount exceeds the supported range.");

    public static readonly Error InvalidCurrency =
        new("Claim.InvalidCurrency", "A valid 3-letter currency code is required.");

    public static readonly Error CurrencyMismatch =
        new("Claim.CurrencyMismatch", "The approved amount currency must match the claimed currency.");

    public static readonly Error DocumentTooLarge =
        new("Claim.DocumentTooLarge", "Document size cannot exceed 10MB.");

    public static readonly Error InvalidDocument =
        new("Claim.InvalidDocument", "The supporting document is incomplete or invalid.");

    public static readonly Error AlreadyApproved =
        new("Claim.AlreadyApproved", "Claim is already approved.");

    public static readonly Error AlreadyRejected =
        new("Claim.AlreadyRejected", "Claim is already rejected.");

    public static readonly Error EmptyRejectionReason =
        new("Claim.EmptyRejectionReason", "Rejection reason is required.");

    public static readonly Error RejectionReasonTooLong =
        new("Claim.RejectionReasonTooLong", "Rejection reason cannot exceed 500 characters.");

    public static readonly Error ApprovedExceedsClaim =
        new("Claim.ApprovedExceedsClaim", "Approved amount cannot exceed claimed amount.");

    public static readonly Error NotFound =
        new("Claim.NotFound", "Claim was not found.");

    public static readonly Error InvalidId =
        new("Claim.InvalidId", "A valid claim identifier is required.");

    public static readonly Error InvalidReference =
        new("Claim.InvalidReference", "Shipment and customer references are required.");

    public static readonly Error InvalidItemQuantity =
        new("Claim.InvalidItemQuantity", "Item quantity must be greater than zero.");

    public static readonly Error EmptyItemDescription =
        new("Claim.EmptyItemDescription", "Item description is required.");

    public static readonly Error ItemDescriptionTooLong =
        new("Claim.ItemDescriptionTooLong", "Item description cannot exceed 500 characters.");
}
