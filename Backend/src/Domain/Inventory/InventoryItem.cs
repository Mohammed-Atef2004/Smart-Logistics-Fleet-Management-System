using Domain.Inventory.Errors;
using Domain.Inventory.Events;
using Domain.Inventory.Rules;
using Domain.Inventory.ValueObjects;
using Domain.SharedKernel;
using Domain.Shipments.ValueObjects;
using Domain.Warehouse.ValueObjects;

namespace Domain.Inventory
{
    /// <summary>
    /// Inventory item aggregate. Quantity, reorder threshold and physical
    /// location are all guarded here so a failed transition never leaves the
    /// aggregate half-updated. Stock levels are immutable value objects.
    /// </summary>
    public sealed class InventoryItem : AggregateRoot<InventoryItemId>
    {
        public ProductInfo ProductInfo { get; private set; } = default!;
        public StockLevel StockLevel { get; private set; } = default!;
        public Weight Weight { get; private set; } = default!;
        public bool IsActive { get; private set; }

        public WarehouseId? WarehouseId { get; private set; }
        public StorageLocationId? StorageLocationId { get; private set; }

        private InventoryItem() { } // EF Core

        private InventoryItem(
            InventoryItemId id,
            ProductInfo productInfo,
            StockLevel stockLevel,
            Weight weight) : base(id)
        {
            ProductInfo = productInfo;
            StockLevel = stockLevel;
            Weight = weight;
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
        }

        // ──────────────────────────── Factory ────────────────────────────

        public static Result<InventoryItem> Create(
            InventoryItemId id,
            ProductInfo productInfo,
            StockLevel stockLevel,
            Weight weight)
        {
            if (id is null || id.Value == Guid.Empty)
                return Result<InventoryItem>.Failure(InventoryErrors.InvalidId);

            if (productInfo is null)
                return Result<InventoryItem>.Failure(InventoryErrors.InvalidProductInfo);

            if (stockLevel is null)
                return Result<InventoryItem>.Failure(InventoryErrors.InvalidStockLevel);

            if (weight is null || weight.Value <= 0)
                return Result<InventoryItem>.Failure(InventoryErrors.InvalidWeight);

            var item = new InventoryItem(id, productInfo, stockLevel, weight);
            item.AddDomainEvent(new InventoryItemCreatedEvent(id, productInfo.Sku, stockLevel.Quantity));

            return Result<InventoryItem>.Success(item);
        }

        // ──────────────────────────── Stock Behaviour ─────────────────────

        public Result AddStock(int units)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            var addResult = StockLevel.Add(units);
            if (addResult.IsFailure)
                return Result.Failure(addResult.Error);

            StockLevel = addResult.Value;
            Touch();
            AddDomainEvent(new StockAddedEvent(Id, units, StockLevel.Quantity));

            return Result.Success();
        }

        public Result RemoveStock(int units)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            var removeResult = StockLevel.Remove(units);
            if (removeResult.IsFailure)
                return Result.Failure(removeResult.Error);

            StockLevel = removeResult.Value;
            Touch();
            AddDomainEvent(new StockRemovedEvent(Id, units, StockLevel.Quantity));

            if (StockLevel.NeedsReorder)
                AddDomainEvent(new ReorderNeededEvent(Id, ProductInfo.Sku, StockLevel.Quantity));

            if (StockLevel.IsOutOfStock)
                AddDomainEvent(new ItemOutOfStockEvent(Id, ProductInfo.Sku));

            return Result.Success();
        }

        public Result AdjustReorderThreshold(int newThreshold)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            var adjustResult = StockLevel.AdjustReorderThreshold(newThreshold);
            if (adjustResult.IsFailure)
                return Result.Failure(adjustResult.Error);

            StockLevel = adjustResult.Value;
            Touch();
            return Result.Success();
        }

        // ──────────────────────────── Location Behaviour ──────────────────

        public Result AssignToLocation(WarehouseId warehouseId, StorageLocationId locationId)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (warehouseId is null || warehouseId.Id == Guid.Empty)
                return Result.Failure(InventoryErrors.InvalidWarehouseId);

            if (locationId is null || locationId.Value == Guid.Empty)
                return Result.Failure(InventoryErrors.InvalidStorageLocationId);

            if (WarehouseId is not null)
                return Result.Failure(InventoryErrors.AlreadyAssignedToLocation);

            WarehouseId = warehouseId;
            StorageLocationId = locationId;
            Touch();

            AddDomainEvent(new ItemLocationAssignedEvent(Id, warehouseId, locationId));
            return Result.Success();
        }

        public Result UnassignFromLocation()
        {
            if (WarehouseId is null)
                return Result.Failure(InventoryErrors.NotAssignedToLocation);

            var previousWarehouseId = WarehouseId;
            var previousLocationId = StorageLocationId;

            WarehouseId = null;
            StorageLocationId = null;
            Touch();

            AddDomainEvent(new ItemLocationUnassignedEvent(Id, previousWarehouseId, previousLocationId!));
            return Result.Success();
        }

        // ──────────────────────────── Other Behaviour ─────────────────────

        public Result UpdateProductInfo(ProductInfo newProductInfo)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (newProductInfo is null)
                return Result.Failure(InventoryErrors.InvalidProductInfo);

            ProductInfo = newProductInfo;
            Touch();
            return Result.Success();
        }

        public Result UpdateWeight(Weight newWeight)
        {
            var ruleResult = CheckRule(new InventoryItemMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (newWeight is null || newWeight.Value <= 0)
                return Result.Failure(InventoryErrors.InvalidWeight);

            Weight = newWeight;
            Touch();
            return Result.Success();
        }

        public Result Deactivate()
        {
            if (!IsActive)
                return Result.Failure(InventoryErrors.AlreadyInactive);

            if (WarehouseId is not null)
                return Result.Failure(InventoryErrors.CannotDeactivateAssignedItem);

            IsActive = false;
            Touch();
            AddDomainEvent(new InventoryItemDeactivatedEvent(Id));

            return Result.Success();
        }

        // ──────────────────────────── Helpers ─────────────────────────────

        private void Touch() => UpdatedAt = DateTime.UtcNow;
    }
}
