using Domain.SharedKernel;

namespace Domain.Warehouse.Errors
{
    public static class StorageLocationErrors
    {
        public static readonly Error LocationEmptyName =
            new("StorageLocation.EmptyName", "Storage location name cannot be empty.");

        public static readonly Error LocationNameTooLong =
            new("StorageLocation.NameTooLong", "Storage location name cannot exceed 200 characters.");

        public static readonly Error LocationNotFound =
            new("StorageLocation.NotFound", "Storage location was not found.");

        public static readonly Error LocationAlreadyExists =
            new("StorageLocation.AlreadyExists", "A storage location with the same name or identifier already exists.");

        public static readonly Error LocationInactive =
            new("StorageLocation.Inactive", "Storage location is not active.");

        public static readonly Error LocationAlreadyInactive =
            new("StorageLocation.AlreadyInactive", "Storage location is already inactive.");

        public static readonly Error LocationHasItems =
            new("StorageLocation.HasAssignedItems", "Cannot remove storage location while it has assigned items.");

        public static readonly Error ItemAlreadyAssigned =
            new("StorageLocation.ItemAlreadyAssigned", "Item is already assigned to this location.");

        public static readonly Error ItemNotAssigned =
            new("StorageLocation.ItemNotAssigned", "Item is not assigned to this location.");

        public static readonly Error InvalidLocationId =
            new("StorageLocation.InvalidId", "A valid storage location identifier is required.");

        public static readonly Error InvalidItemId =
            new("StorageLocation.InvalidItemId", "A valid inventory item identifier is required.");

        public static readonly Error InvalidCapacity =
            new("StorageLocation.InvalidCapacity", "A valid storage capacity is required.");
    }
}
