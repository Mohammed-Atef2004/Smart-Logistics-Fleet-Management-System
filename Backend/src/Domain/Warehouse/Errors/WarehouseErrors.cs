using Domain.SharedKernel;

namespace Domain.Warehouse.Errors
{
    public static class WarehouseErrors
    {
        public static readonly Error EmptyName =
            new("Warehouse.EmptyName", "Warehouse name cannot be empty.");

        public static readonly Error NameTooLong =
            new("Warehouse.NameTooLong", "Warehouse name cannot exceed 200 characters.");

        public static readonly Error InvalidId =
            new("Warehouse.InvalidId", "A valid warehouse identifier is required.");

        public static readonly Error InvalidAddress =
            new("Warehouse.InvalidAddress", "A valid warehouse address is required.");

        public static readonly Error DuplicateName =
            new("Warehouse.DuplicateName", "A warehouse with the same name already exists.");

        public static readonly Error Inactive =
            new("Warehouse.Inactive", "Warehouse is not active.");

        public static readonly Error AlreadyInactive =
            new("Warehouse.AlreadyInactive", "Warehouse is already inactive.");

        public static readonly Error HasAssignedItems =
            new("Warehouse.HasAssignedItems", "Cannot deactivate warehouse while storage locations have assigned items.");

        public static readonly Error NotFound =
            new("Warehouse.NotFound", "Warehouse was not found.");
    }
}
