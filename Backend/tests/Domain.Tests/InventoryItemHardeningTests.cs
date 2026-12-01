using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.Enums;
using Domain.Shipments.ValueObjects;
using Domain.Warehouse.ValueObjects;
using FluentAssertions;

namespace Domain.Tests;

/// <summary>
/// Guards added while hardening the InventoryItem aggregate: null/value
/// guards, immutable stock transitions and no partial mutation on failure.
/// </summary>
public class InventoryItemHardeningTests
{
    private static InventoryItem CreateItem(int quantity = 10, int reorderThreshold = 5)
        => InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create("SKU-1", "Widget").Value,
            StockLevel.Create(quantity, reorderThreshold).Value,
            Weight.Create(2, WeightUnit.Kg).Value).Value;

    [Fact]
    public void Create_WithEmptyId_Should_Fail()
    {
        var result = InventoryItem.Create(
            InventoryItemId.From(Guid.Empty),
            ProductInfo.Create("SKU-1", "Widget").Value,
            StockLevel.Create(1, 0).Value,
            Weight.Create(1, WeightUnit.Kg).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidId);
    }

    [Fact]
    public void Create_WithNullProductInfo_Should_Fail()
    {
        var result = InventoryItem.Create(
            InventoryItemId.New(),
            null!,
            StockLevel.Create(1, 0).Value,
            Weight.Create(1, WeightUnit.Kg).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidProductInfo);
    }

    [Fact]
    public void Create_WithNullStockLevel_Should_Fail()
    {
        var result = InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create("SKU-1", "Widget").Value,
            null!,
            Weight.Create(1, WeightUnit.Kg).Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidStockLevel);
    }

    [Fact]
    public void Create_WithNullWeight_Should_Fail()
    {
        var result = InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create("SKU-1", "Widget").Value,
            StockLevel.Create(1, 0).Value,
            null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidWeight);
    }

    [Fact]
    public void AddStock_WithZeroUnits_Should_Fail_WithoutMutating()
    {
        var item = CreateItem(quantity: 10);

        var result = item.AddStock(0);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.InvalidUnits);
        item.StockLevel.Quantity.Should().Be(10);
    }

    [Fact]
    public void RemoveStock_WhenInsufficient_Should_NotMutate()
    {
        var item = CreateItem(quantity: 3);

        var result = item.RemoveStock(10);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.InsufficientStock);
        item.StockLevel.Quantity.Should().Be(3);
    }

    [Fact]
    public void UpdateWeight_WithNull_Should_Fail()
    {
        var item = CreateItem();

        var result = item.UpdateWeight(null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidWeight);
    }

    [Fact]
    public void AssignToLocation_WithEmptyLocationId_Should_Fail()
    {
        var item = CreateItem();

        var result = item.AssignToLocation(WarehouseId.New(), StorageLocationId.From(Guid.Empty));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidStorageLocationId);
        item.WarehouseId.Should().BeNull();
    }

    [Fact]
    public void AssignToLocation_WithEmptyWarehouseId_Should_Fail()
    {
        var item = CreateItem();

        var result = item.AssignToLocation(WarehouseId.From(Guid.Empty), StorageLocationId.New());

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.InvalidWarehouseId);
    }

    [Fact]
    public void UnassignFromLocation_WhenNotAssigned_Should_Fail()
    {
        var item = CreateItem();

        var result = item.UnassignFromLocation();

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.NotAssignedToLocation);
    }

    [Fact]
    public void AdjustReorderThreshold_WhenInactive_Should_Fail()
    {
        var item = CreateItem();
        item.Deactivate();

        var result = item.AdjustReorderThreshold(10);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.Inactive);
    }
}
