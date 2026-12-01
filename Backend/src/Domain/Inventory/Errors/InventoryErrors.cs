using Domain.SharedKernel;

namespace Domain.Inventory.Errors
{
    public static class InventoryErrors
    {
        public static readonly Error Inactive =
            new("InventoryItem.Inactive", "Inventory item is not active.");

        public static readonly Error AlreadyInactive =
            new("InventoryItem.AlreadyInactive", "Inventory item is already inactive.");

        public static readonly Error AlreadyAssignedToLocation =
            new("InventoryItem.AlreadyAssignedToLocation", "Inventory item is already assigned to a storage location.");

        public static readonly Error NotAssignedToLocation =
            new("InventoryItem.NotAssignedToLocation", "Inventory item is not assigned to any storage location.");

        public static readonly Error CannotDeactivateAssignedItem =
            new("InventoryItem.CannotDeactivateAssignedItem", "Cannot deactivate an item that is assigned to a storage location.");

        public static readonly Error InvalidId =
            new("InventoryItem.InvalidId", "A valid inventory item identifier is required.");

        public static readonly Error InvalidProductInfo =
            new("InventoryItem.InvalidProductInfo", "A valid product information value is required.");

        public static readonly Error InvalidStockLevel =
            new("InventoryItem.InvalidStockLevel", "A valid stock level value is required.");

        public static readonly Error InvalidWeight =
            new("InventoryItem.InvalidWeight", "A weight greater than zero is required.");

        public static readonly Error InvalidWarehouseId =
            new("InventoryItem.InvalidWarehouseId", "A valid warehouse identifier is required.");

        public static readonly Error InvalidStorageLocationId =
            new("InventoryItem.InvalidStorageLocationId", "A valid storage location identifier is required.");

        public static readonly Error NotFound =
            new("InventoryItem.NotFound", "Inventory item was not found.");
    }
}
