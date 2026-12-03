using Domain.Claims.Errors;
using Domain.SharedKernel;

namespace Domain.Claims.ValueObjects;

public sealed class ClaimItem
{
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; private set; }
    public string Description { get; private set; } = default!;
    public ClaimAmount UnitValue { get; private set; } = default!;
    public int Quantity { get; private set; }

    /// <summary>Unit value multiplied by quantity. Creation guards the overflow.</summary>
    public ClaimAmount TotalValue => ClaimAmount.Of(UnitValue.Value * Quantity, UnitValue.Currency);

    private ClaimItem() { } // EF Core

    internal static Result<ClaimItem> Create(string? description, ClaimAmount? unitValue, int quantity)
    {
        var normalizedDescription = description?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedDescription))
            return Result<ClaimItem>.Failure(ClaimErrors.EmptyItemDescription);

        if (normalizedDescription.Length > MaxDescriptionLength)
            return Result<ClaimItem>.Failure(ClaimErrors.ItemDescriptionTooLong);

        if (unitValue is null || !unitValue.IsPositive())
            return Result<ClaimItem>.Failure(ClaimErrors.InvalidAmount);

        if (quantity <= 0)
            return Result<ClaimItem>.Failure(ClaimErrors.InvalidItemQuantity);

        // Guard the multiplication in TotalValue before it can overflow.
        if (unitValue.Value > decimal.MaxValue / quantity)
            return Result<ClaimItem>.Failure(ClaimErrors.AmountOverflow);

        return Result<ClaimItem>.Success(new ClaimItem
        {
            Id = Guid.NewGuid(),
            Description = normalizedDescription,
            UnitValue = unitValue,
            Quantity = quantity
        });
    }
}
