namespace Domain.Inventory.Enums;

/// <summary>Direction and origin of a stock movement.</summary>
public enum InventoryMovementType
{
    InitialStock = 1,
    StockAdded = 2,
    StockRemoved = 3
}
