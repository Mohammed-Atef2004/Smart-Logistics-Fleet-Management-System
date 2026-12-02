using Domain.SharedKernel;

namespace Domain.Inventory.Errors;

public static class InventoryMovementErrors
{
    public static readonly Error InvalidItem =
        new("InventoryMovement.InvalidItem", "A valid inventory item identifier is required.");

    public static readonly Error InvalidType =
        new("InventoryMovement.InvalidType", "Unknown inventory movement type.");

    public static readonly Error InvalidUnits =
        new("InventoryMovement.InvalidUnits", "Movement units must be greater than zero.");

    public static readonly Error InvalidResultingQuantity =
        new("InventoryMovement.InvalidResultingQuantity", "Resulting quantity cannot be negative.");

    public static readonly Error ReasonTooLong =
        new("InventoryMovement.ReasonTooLong", $"Movement reason cannot exceed {InventoryMovement.MaxReasonLength} characters.");
}
