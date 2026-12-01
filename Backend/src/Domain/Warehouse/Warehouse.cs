using Domain.Inventory.ValueObjects;
using Domain.SharedKernel;
using Domain.Warehouse.Errors;
using Domain.Warehouse.Events;
using Domain.Warehouse.Rules;
using Domain.Warehouse.ValueObjects;

namespace Domain.Warehouse
{
    /// <summary>
    /// Warehouse aggregate root. It owns its storage locations and enforces
    /// the rules that protect their capacity, uniqueness and lifecycle.
    /// </summary>
    public sealed class Warehouse : AggregateRoot<WarehouseId>
    {
        public const int MaxNameLength = 200;

        public string Name { get; private set; } = default!;
        public Address Address { get; private set; } = default!;
        public bool IsActive { get; private set; }

        private readonly List<StorageLocation> _storageLocations = new();
        public IReadOnlyCollection<StorageLocation> StorageLocations => _storageLocations.AsReadOnly();

        private Warehouse() { } // EF Core

        private Warehouse(WarehouseId id, string name, Address address) : base(id)
        {
            Name = name;
            Address = address;
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
        }

        // ──────────────────────────── Factory ────────────────────────────

        public static Result<Warehouse> Create(WarehouseId id, string name, Address address)
        {
            if (id is null || id.Id == Guid.Empty)
                return Result<Warehouse>.Failure(WarehouseErrors.InvalidId);

            if (address is null)
                return Result<Warehouse>.Failure(WarehouseErrors.InvalidAddress);

            var normalizedName = name?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result<Warehouse>.Failure(WarehouseErrors.EmptyName);

            if (normalizedName.Length > MaxNameLength)
                return Result<Warehouse>.Failure(WarehouseErrors.NameTooLong);

            var warehouse = new Warehouse(id, normalizedName, address);
            warehouse.AddDomainEvent(new WarehouseCreatedEvent(id, normalizedName));

            return Result<Warehouse>.Success(warehouse);
        }

        // ──────────────────────────── Behaviour ──────────────────────────

        public Result AddStorageLocation(StorageLocationId locationId, string name, Capacity capacity)
        {
            var ruleResult = CheckRule(new WarehouseMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (locationId is null || locationId.Value == Guid.Empty)
                return Result.Failure(StorageLocationErrors.InvalidLocationId);

            if (capacity is null)
                return Result.Failure(StorageLocationErrors.InvalidCapacity);

            var normalizedName = name?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result.Failure(StorageLocationErrors.LocationEmptyName);

            if (_storageLocations.Any(l => l.Id == locationId) ||
                _storageLocations.Any(l => string.Equals(l.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
                return Result.Failure(StorageLocationErrors.LocationAlreadyExists);

            var locationResult = StorageLocation.Create(locationId, normalizedName, capacity);
            if (locationResult.IsFailure)
                return Result.Failure(locationResult.Error);

            _storageLocations.Add(locationResult.Value);
            Touch();
            AddDomainEvent(new StorageLocationAddedEvent(Id, locationId, normalizedName));

            return Result.Success();
        }

        public Result AssignItemToLocation(StorageLocationId locationId, InventoryItemId itemId)
        {
            var ruleResult = CheckRule(new WarehouseMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (itemId is null || itemId.Value == Guid.Empty)
                return Result.Failure(StorageLocationErrors.InvalidItemId);

            var location = GetLocation(locationId);
            if (location is null)
                return Result.Failure(StorageLocationErrors.LocationNotFound);

            var assignResult = location.AssignItem(itemId);
            if (assignResult.IsFailure)
                return Result.Failure(assignResult.Error);

            Touch();
            AddDomainEvent(new ItemAssignedToLocationEvent(Id, locationId, itemId));
            return Result.Success();
        }

        public Result UnassignItemFromLocation(StorageLocationId locationId, InventoryItemId itemId)
        {
            var location = GetLocation(locationId);
            if (location is null)
                return Result.Failure(StorageLocationErrors.LocationNotFound);

            var unassignResult = location.UnassignItem(itemId);
            if (unassignResult.IsFailure)
                return Result.Failure(unassignResult.Error);

            Touch();
            AddDomainEvent(new ItemUnassignedFromLocationEvent(Id, locationId, itemId));
            return Result.Success();
        }

        public Result RemoveStorageLocation(StorageLocationId locationId)
        {
            var ruleResult = CheckRule(new WarehouseMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            var location = GetLocation(locationId);
            if (location is null)
                return Result.Failure(StorageLocationErrors.LocationNotFound);

            var deactivateResult = location.Deactivate();
            if (deactivateResult.IsFailure)
                return Result.Failure(deactivateResult.Error);

            _storageLocations.Remove(location);
            Touch();
            AddDomainEvent(new StorageLocationRemovedEvent(Id, locationId));

            return Result.Success();
        }

        public Result UpdateAddress(Address newAddress)
        {
            var ruleResult = CheckRule(new WarehouseMustBeActiveRule(IsActive));
            if (ruleResult.IsFailure) return ruleResult;

            if (newAddress is null)
                return Result.Failure(WarehouseErrors.InvalidAddress);

            Address = newAddress;
            Touch();
            AddDomainEvent(new WarehouseAddressUpdatedEvent(Id, newAddress));

            return Result.Success();
        }

        public Result Deactivate()
        {
            if (!IsActive)
                return Result.Failure(WarehouseErrors.AlreadyInactive);

            if (_storageLocations.Any(l => l.AssignedItems.Any()))
                return Result.Failure(WarehouseErrors.HasAssignedItems);

            IsActive = false;
            Touch();
            AddDomainEvent(new WarehouseDeactivatedEvent(Id));

            return Result.Success();
        }

        // ──────────────────────────── Helpers ────────────────────────────

        public int TotalCapacity => _storageLocations.Sum(l => l.Capacity.MaxSlots);
        public int AvailableCapacity => _storageLocations.Sum(l => l.Capacity.AvailableSlots);

        private StorageLocation? GetLocation(StorageLocationId locationId)
            => locationId is null
                ? null
                : _storageLocations.FirstOrDefault(l => l.Id == locationId);

        private void Touch() => UpdatedAt = DateTime.UtcNow;
    }
}
