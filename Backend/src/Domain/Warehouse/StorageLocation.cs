using Domain.Common;
using Domain.Inventory.ValueObjects;
using Domain.SharedKernel;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;

namespace Domain.Warehouse
{
    /// <summary>
    /// Storage location inside a warehouse. It reserves one capacity slot per
    /// assigned item and refuses to deactivate while items are still stored.
    /// </summary>
    public sealed class StorageLocation : Entity<StorageLocationId>
    {
        public const int MaxNameLength = 200;

        public string Name { get; private set; } = default!;
        public Capacity Capacity { get; private set; } = default!;
        public bool IsActive { get; private set; }

        // Assigned items are stored as primitive ids; the inventory aggregate
        // owns the authoritative cross-reference.
        private readonly List<Guid> _assignedItemIds = new();
        public IReadOnlyCollection<Guid> AssignedItems => _assignedItemIds.AsReadOnly();

        private StorageLocation() { } // EF Core

        private StorageLocation(StorageLocationId id, string name, Capacity capacity) : base(id)
        {
            Name = name;
            Capacity = capacity;
            IsActive = true;
        }

        internal static Result<StorageLocation> Create(StorageLocationId id, string name, Capacity capacity)
        {
            if (id is null || id.Value == Guid.Empty)
                return Result<StorageLocation>.Failure(StorageLocationErrors.InvalidLocationId);

            if (capacity is null)
                return Result<StorageLocation>.Failure(StorageLocationErrors.InvalidCapacity);

            var normalizedName = name?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result<StorageLocation>.Failure(StorageLocationErrors.LocationEmptyName);

            if (normalizedName.Length > MaxNameLength)
                return Result<StorageLocation>.Failure(StorageLocationErrors.LocationNameTooLong);

            return Result<StorageLocation>.Success(new StorageLocation(id, normalizedName, capacity));
        }

        internal Result AssignItem(InventoryItemId itemId)
        {
            if (!IsActive)
                return Result.Failure(StorageLocationErrors.LocationInactive);

            if (itemId is null || itemId.Value == Guid.Empty)
                return Result.Failure(StorageLocationErrors.InvalidItemId);

            if (_assignedItemIds.Contains(itemId.Value))
                return Result.Failure(StorageLocationErrors.ItemAlreadyAssigned);

            var reserveResult = Capacity.Reserve();
            if (reserveResult.IsFailure)
                return Result.Failure(reserveResult.Error);

            Capacity = reserveResult.Value;
            _assignedItemIds.Add(itemId.Value);

            return Result.Success();
        }

        internal Result UnassignItem(InventoryItemId itemId)
        {
            if (itemId is null || itemId.Value == Guid.Empty)
                return Result.Failure(StorageLocationErrors.InvalidItemId);

            if (!_assignedItemIds.Contains(itemId.Value))
                return Result.Failure(StorageLocationErrors.ItemNotAssigned);

            var releaseResult = Capacity.Release();
            if (releaseResult.IsFailure)
                return Result.Failure(releaseResult.Error);

            Capacity = releaseResult.Value;
            _assignedItemIds.Remove(itemId.Value);

            return Result.Success();
        }

        internal Result Deactivate()
        {
            if (!IsActive)
                return Result.Failure(StorageLocationErrors.LocationAlreadyInactive);

            if (_assignedItemIds.Any())
                return Result.Failure(StorageLocationErrors.LocationHasItems);

            IsActive = false;
            return Result.Success();
        }

        internal Result Rename(string newName)
        {
            var normalizedName = newName?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result.Failure(StorageLocationErrors.LocationEmptyName);

            if (normalizedName.Length > MaxNameLength)
                return Result.Failure(StorageLocationErrors.LocationNameTooLong);

            Name = normalizedName;
            return Result.Success();
        }
    }
}
