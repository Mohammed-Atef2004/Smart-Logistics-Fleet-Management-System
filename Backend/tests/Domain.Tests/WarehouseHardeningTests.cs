using Domain.Inventory.ValueObjects;
using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;
using FluentAssertions;
using WarehouseAggregate = Domain.Warehouse.Warehouse;

namespace Domain.Tests.Warehouses;

/// <summary>
/// Guards added while hardening the Warehouse aggregate, StorageLocation and
/// Address: trimming, length limits, duplicate location names, capacity
/// accounting and the rule that a location with items cannot be removed.
/// </summary>
public class WarehouseHardeningTests
{
    private static WarehouseAggregate CreateWarehouse()
        => WarehouseAggregate.Create(
            WarehouseId.New(),
            "Main Warehouse",
            Address.Create("Street 1", "Cairo", "Egypt", "11511").Value).Value;

    private static WarehouseAggregate CreateWarehouseWithLocation(
        out StorageLocationId locationId,
        int maxSlots = 10)
    {
        var warehouse = CreateWarehouse();
        locationId = StorageLocationId.New();
        warehouse.AddStorageLocation(locationId, "Loc-1", Capacity.Create(maxSlots).Value)
            .IsSuccess.Should().BeTrue();
        return warehouse;
    }

    // ───────────────────────── Create ─────────────────────────

    [Fact]
    public void Create_Should_TrimName()
    {
        var result = WarehouseAggregate.Create(
            WarehouseId.New(),
            "  Main Warehouse  ",
            Address.Create("Street", "City", "Country", "12345").Value);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Main Warehouse");
    }

    [Fact]
    public void Create_WithEmptyId_Should_Fail()
    {
        var result = WarehouseAggregate.Create(
            WarehouseId.From(Guid.Empty),
            "Main",
            Address.Create("Street", "City", "Country", "12345").Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.InvalidId);
    }

    [Fact]
    public void Create_WithNullAddress_Should_Fail()
    {
        var result = WarehouseAggregate.Create(WarehouseId.New(), "Main", null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.InvalidAddress);
    }

    [Fact]
    public void Create_WithTooLongName_Should_Fail()
    {
        var result = WarehouseAggregate.Create(
            WarehouseId.New(),
            new string('W', WarehouseAggregate.MaxNameLength + 1),
            Address.Create("Street", "City", "Country", "12345").Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.NameTooLong);
    }

    // ───────────────────────── Storage Location ─────────────────────────

    [Fact]
    public void AddStorageLocation_Should_TrimName()
    {
        var warehouse = CreateWarehouse();

        var result = warehouse.AddStorageLocation(
            StorageLocationId.New(),
            "  Loc-1  ",
            Capacity.Create(10).Value);

        result.IsSuccess.Should().BeTrue();
        warehouse.StorageLocations.Single().Name.Should().Be("Loc-1");
    }

    [Fact]
    public void AddStorageLocation_WithDuplicateNameDifferentCase_Should_Fail()
    {
        var warehouse = CreateWarehouse();
        warehouse.AddStorageLocation(StorageLocationId.New(), "Loc-1", Capacity.Create(10).Value);

        var result = warehouse.AddStorageLocation(
            StorageLocationId.New(),
            "loc-1",
            Capacity.Create(10).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StorageLocationErrors.LocationAlreadyExists);
    }

    [Fact]
    public void AddStorageLocation_WithEmptyId_Should_Fail()
    {
        var warehouse = CreateWarehouse();

        var result = warehouse.AddStorageLocation(
            StorageLocationId.From(Guid.Empty),
            "Loc-1",
            Capacity.Create(10).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StorageLocationErrors.InvalidLocationId);
    }

    [Fact]
    public void Capacity_Should_ReflectAssignedItems()
    {
        var warehouse = CreateWarehouseWithLocation(out var locationId, maxSlots: 2);

        warehouse.TotalCapacity.Should().Be(2);
        warehouse.AvailableCapacity.Should().Be(2);

        warehouse.AssignItemToLocation(locationId, InventoryItemId.New())
            .IsSuccess.Should().BeTrue();

        warehouse.AvailableCapacity.Should().Be(1);
    }

    [Fact]
    public void AssignItemToLocation_Twice_Should_Fail()
    {
        var warehouse = CreateWarehouseWithLocation(out var locationId);
        var itemId = InventoryItemId.New();
        warehouse.AssignItemToLocation(locationId, itemId).IsSuccess.Should().BeTrue();

        var result = warehouse.AssignItemToLocation(locationId, itemId);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StorageLocationErrors.ItemAlreadyAssigned);
    }

    [Fact]
    public void AssignItemToLocation_WhenCapacityFull_Should_Fail()
    {
        var warehouse = CreateWarehouseWithLocation(out var locationId, maxSlots: 1);
        warehouse.AssignItemToLocation(locationId, InventoryItemId.New()).IsSuccess.Should().BeTrue();

        var result = warehouse.AssignItemToLocation(locationId, InventoryItemId.New());

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(CapacityErrors.InsufficientCapacity);
    }

    [Fact]
    public void UnassignItem_WhenNotAssigned_Should_Fail()
    {
        var warehouse = CreateWarehouseWithLocation(out var locationId);

        var result = warehouse.UnassignItemFromLocation(locationId, InventoryItemId.New());

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StorageLocationErrors.ItemNotAssigned);
    }

    [Fact]
    public void RemoveStorageLocation_WithAssignedItems_Should_Fail()
    {
        var warehouse = CreateWarehouseWithLocation(out var locationId);
        warehouse.AssignItemToLocation(locationId, InventoryItemId.New()).IsSuccess.Should().BeTrue();

        var result = warehouse.RemoveStorageLocation(locationId);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StorageLocationErrors.LocationHasItems);
        warehouse.StorageLocations.Should().HaveCount(1);
    }

    // ───────────────────────── Address ─────────────────────────

    [Fact]
    public void UpdateAddress_WithNull_Should_Fail()
    {
        var warehouse = CreateWarehouse();

        var result = warehouse.UpdateAddress(null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.InvalidAddress);
    }

    [Fact]
    public void Address_Should_TrimValues()
    {
        var result = Address.Create("  Street  ", "  Cairo  ", "  Egypt  ", "  11511  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Street.Should().Be("Street");
        result.Value.City.Should().Be("Cairo");
        result.Value.Country.Should().Be("Egypt");
        result.Value.ZipCode.Should().Be("11511");
    }

    [Fact]
    public void Address_Should_RejectTooLongStreet()
    {
        var result = Address.Create(
            new string('S', Address.MaxStreetLength + 1), "Cairo", "Egypt", "11511");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AddressErrors.StreetTooLong);
    }
}
