using Application.Tests.Fakes;
using Application.Warehouses.AddStorageLocation;
using Application.Warehouses.AssignItemToLocation;
using Application.Warehouses.CreateWarehouse;
using Application.Warehouses.DeactivateWarehouse;
using Application.Warehouses.UnassignItemFromLocation;
using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.Enums;
using Domain.Shipments.ValueObjects;
using Domain.Warehouse;
using Domain.Warehouse.Errors;
using Domain.Warehouse.ValueObjects;
using FluentAssertions;
using WarehouseAggregate = Domain.Warehouse.Warehouse;

namespace Application.Tests.Features.Warehouse;

/// <summary>
/// Handler-level tests for the Warehouse module: duplicate-name protection,
/// tracked reads, and cross-aggregate assignment guards that must reject
/// before mutating either aggregate.
/// </summary>
public class WarehouseHandlerTests
{
    private readonly FakeWarehouseRepository _warehouseRepo = new();
    private readonly FakeInventoryItemRepository _itemRepo = new();
    private readonly FakeUnitOfWork _uow = new();

    private static WarehouseAggregate NewWarehouse(string name = "Main Warehouse")
        => WarehouseAggregate.Create(
            WarehouseId.New(),
            name,
            Address.Create("Street", "City", "Country", "12345").Value).Value;

    private static InventoryItem NewItem(bool isActive = true)
    {
        var item = InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create("SKU-1", "Widget").Value,
            StockLevel.Create(10, 5).Value,
            Weight.Create(2, WeightUnit.Kg).Value).Value;

        if (!isActive)
            item.Deactivate();

        return item;
    }

    private static StorageLocationId AddLocation(WarehouseAggregate warehouse, string name = "Loc-1", int capacity = 10)
    {
        var locationId = StorageLocationId.New();
        warehouse.AddStorageLocation(locationId, name, Capacity.Create(capacity).Value)
            .IsSuccess.Should().BeTrue();
        return locationId;
    }

    // ───────────────────── CreateWarehouse ─────────────────────

    [Fact]
    public async Task Create_ValidCommand_Should_TrimAndAdd()
    {
        var handler = new CreateWarehouseCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new CreateWarehouseCommand("  Main Warehouse  ", "Street", "City", "Country", "12345"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _warehouseRepo.Added.Should().ContainSingle();
        _warehouseRepo.Added[0].Name.Should().Be("Main Warehouse");
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_DuplicateName_Should_Fail_WithoutAdding()
    {
        _warehouseRepo.Seed(NewWarehouse("Main Warehouse"));
        var handler = new CreateWarehouseCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new CreateWarehouseCommand("main warehouse", "Street", "City", "Country", "12345"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.DuplicateName);
        _warehouseRepo.Added.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_BlankName_Should_Fail()
    {
        var handler = new CreateWarehouseCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new CreateWarehouseCommand("   ", "Street", "City", "Country", "12345"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.EmptyName);
    }

    // ───────────────────── AddStorageLocation ─────────────────────

    [Fact]
    public async Task AddStorageLocation_Should_UseTrackedRead_AndPersist()
    {
        var warehouse = NewWarehouse();
        _warehouseRepo.Seed(warehouse);
        var handler = new AddStorageLocationCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new AddStorageLocationCommand(warehouse.Id.Id, "Loc-1", 10),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _warehouseRepo.TrackedLookups.Should().Be(1);
        warehouse.StorageLocations.Should().ContainSingle();
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task AddStorageLocation_MissingWarehouse_Should_ReturnNotFound()
    {
        var handler = new AddStorageLocationCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new AddStorageLocationCommand(Guid.NewGuid(), "Loc-1", 10),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.NotFound);
        _uow.SaveCount.Should().Be(0);
    }

    // ───────────────────── Assign / Unassign ─────────────────────

    [Fact]
    public async Task AssignItem_Should_AssignBothSides_AndSave()
    {
        var warehouse = NewWarehouse();
        var locationId = AddLocation(warehouse);
        var item = NewItem();
        _warehouseRepo.Seed(warehouse);
        _itemRepo.Seed(item);
        var handler = new AssignItemToLocationCommandHandler(_warehouseRepo, _itemRepo, _uow);

        var result = await handler.Handle(
            new AssignItemToLocationCommand(warehouse.Id.Id, locationId.Value, item.Id.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.WarehouseId.Should().Be(warehouse.Id);
        item.StorageLocationId.Should().Be(locationId);
        warehouse.StorageLocations.Single().AssignedItems.Should().Contain(item.Id.Value);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task AssignItem_WhenAlreadyAssigned_Should_Fail_WithoutMutatingWarehouse()
    {
        var warehouse = NewWarehouse();
        var locationId = AddLocation(warehouse);
        var item = NewItem();
        item.AssignToLocation(WarehouseId.New(), StorageLocationId.New());
        _warehouseRepo.Seed(warehouse);
        _itemRepo.Seed(item);
        var handler = new AssignItemToLocationCommandHandler(_warehouseRepo, _itemRepo, _uow);

        var result = await handler.Handle(
            new AssignItemToLocationCommand(warehouse.Id.Id, locationId.Value, item.Id.Value),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.AlreadyAssignedToLocation);
        warehouse.StorageLocations.Single().AssignedItems.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task AssignItem_WhenItemInactive_Should_Fail_WithoutMutatingWarehouse()
    {
        var warehouse = NewWarehouse();
        var locationId = AddLocation(warehouse);
        var item = NewItem(isActive: false);
        _warehouseRepo.Seed(warehouse);
        _itemRepo.Seed(item);
        var handler = new AssignItemToLocationCommandHandler(_warehouseRepo, _itemRepo, _uow);

        var result = await handler.Handle(
            new AssignItemToLocationCommand(warehouse.Id.Id, locationId.Value, item.Id.Value),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.Inactive);
        warehouse.StorageLocations.Single().AssignedItems.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task UnassignItem_FromWrongLocation_Should_Fail()
    {
        var warehouse = NewWarehouse();
        var locationA = AddLocation(warehouse, "Loc-A");
        var locationB = AddLocation(warehouse, "Loc-B");
        var item = NewItem();
        warehouse.AssignItemToLocation(locationA, item.Id).IsSuccess.Should().BeTrue();
        item.AssignToLocation(warehouse.Id, locationA).IsSuccess.Should().BeTrue();
        _warehouseRepo.Seed(warehouse);
        _itemRepo.Seed(item);
        var handler = new UnassignItemFromLocationCommandHandler(_warehouseRepo, _itemRepo, _uow);

        var result = await handler.Handle(
            new UnassignItemFromLocationCommand(warehouse.Id.Id, locationB.Value, item.Id.Value),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.NotAssignedToLocation);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task UnassignItem_Should_ClearBothSides_AndSave()
    {
        var warehouse = NewWarehouse();
        var locationId = AddLocation(warehouse);
        var item = NewItem();
        warehouse.AssignItemToLocation(locationId, item.Id).IsSuccess.Should().BeTrue();
        item.AssignToLocation(warehouse.Id, locationId).IsSuccess.Should().BeTrue();
        _warehouseRepo.Seed(warehouse);
        _itemRepo.Seed(item);
        var handler = new UnassignItemFromLocationCommandHandler(_warehouseRepo, _itemRepo, _uow);

        var result = await handler.Handle(
            new UnassignItemFromLocationCommand(warehouse.Id.Id, locationId.Value, item.Id.Value),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.WarehouseId.Should().BeNull();
        warehouse.StorageLocations.Single().AssignedItems.Should().BeEmpty();
        _uow.SaveCount.Should().Be(1);
    }

    // ───────────────────── Deactivate ─────────────────────

    [Fact]
    public async Task Deactivate_WithAssignedItems_Should_Fail()
    {
        var warehouse = NewWarehouse();
        var locationId = AddLocation(warehouse);
        warehouse.AssignItemToLocation(locationId, InventoryItemId.New()).IsSuccess.Should().BeTrue();
        _warehouseRepo.Seed(warehouse);
        var handler = new DeactivateWarehouseCommandHandler(_warehouseRepo, _uow);

        var result = await handler.Handle(
            new DeactivateWarehouseCommand(warehouse.Id.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WarehouseErrors.HasAssignedItems);
        warehouse.IsActive.Should().BeTrue();
        _uow.SaveCount.Should().Be(0);
    }
}
