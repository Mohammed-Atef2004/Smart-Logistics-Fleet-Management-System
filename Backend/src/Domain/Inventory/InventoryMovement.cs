using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using Domain.SharedKernel;

namespace Domain.Inventory;

/// <summary>
/// Append-only stock movement. The aggregate only keeps the current quantity;
/// demand forecasting needs the outflow history, so every stock operation also
/// writes one of these rows.
///
/// <see cref="Units"/> is always a positive magnitude; <see cref="Type"/> says
/// whether it entered or left the warehouse. <see cref="ResultingQuantity"/> is
/// the snapshot immediately after the movement, which makes the history
/// self-contained.
/// </summary>
public sealed class InventoryMovement : Entity<Guid>
{
    public const int MaxReasonLength = 500;

    public Guid InventoryItemId { get; private set; }
    public InventoryMovementType Type { get; private set; }
    public int Units { get; private set; }
    public int ResultingQuantity { get; private set; }
    public string? Reason { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private InventoryMovement() { } // EF Core

    private InventoryMovement(
        Guid inventoryItemId,
        InventoryMovementType type,
        int units,
        int resultingQuantity,
        string? reason,
        DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        InventoryItemId = inventoryItemId;
        Type = type;
        Units = units;
        ResultingQuantity = resultingQuantity;
        Reason = reason;
        OccurredAt = occurredAt;
    }

    public static Result<InventoryMovement> Create(
        Guid inventoryItemId,
        InventoryMovementType type,
        int units,
        int resultingQuantity,
        string? reason = null,
        DateTime? occurredAt = null)
    {
        if (inventoryItemId == Guid.Empty)
            return Result<InventoryMovement>.Failure(InventoryMovementErrors.InvalidItem);

        if (!Enum.IsDefined(type))
            return Result<InventoryMovement>.Failure(InventoryMovementErrors.InvalidType);

        if (units <= 0)
            return Result<InventoryMovement>.Failure(InventoryMovementErrors.InvalidUnits);

        if (resultingQuantity < 0)
            return Result<InventoryMovement>.Failure(InventoryMovementErrors.InvalidResultingQuantity);

        var normalizedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        if (normalizedReason is { Length: > MaxReasonLength })
            return Result<InventoryMovement>.Failure(InventoryMovementErrors.ReasonTooLong);

        return Result<InventoryMovement>.Success(
            new InventoryMovement(
                inventoryItemId,
                type,
                units,
                resultingQuantity,
                normalizedReason,
                occurredAt ?? DateTime.UtcNow));
    }
}
