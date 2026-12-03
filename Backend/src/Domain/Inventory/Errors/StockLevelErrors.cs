using Domain.SharedKernel;

namespace Domain.Inventory.Errors
{
    public static class StockLevelErrors
    {
        public static readonly Error NegativeQuantity =
            new("StockLevel.NegativeQuantity", "Quantity cannot be negative.");

        public static readonly Error NegativeReorderThreshold =
            new("StockLevel.NegativeReorderThreshold", "Reorder threshold cannot be negative.");

        public static readonly Error InsufficientStock =
            new("StockLevel.InsufficientStock", "Insufficient stock to complete the operation.");

        public static readonly Error InvalidUnits =
            new("StockLevel.InvalidUnits", "Units must be greater than zero.");

        public static readonly Error QuantityOverflow =
            new("StockLevel.QuantityOverflow", "The resulting quantity would exceed the supported range.");
    }
}
