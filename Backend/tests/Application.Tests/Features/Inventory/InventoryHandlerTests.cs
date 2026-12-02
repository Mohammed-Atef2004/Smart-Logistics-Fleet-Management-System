using Application.Inventory.AddStock;
using Application.Inventory.CreateInventoryItem;
using Application.Inventory.RemoveStock;
using Application.Inventory.UpdateProductInfo;
using Application.Inventory.UpdateWeight;
using Application.Tests.Fakes;
using Domain.Inventory;
using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using Domain.Shipments.Enums;
using Domain.Shipments.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Inventory;

/// <summary>
/// Handler-level tests for the Inventory module: duplicate-SKU protection,
/// safe weight-unit parsing, tracked reads for write flows and the
/// value-object failures that used to throw or be swallowed.
/// </summary>
public class InventoryHandlerTests
{
    private readonly FakeInventoryItemRepository _repo = new();
    private readonly FakeInventoryMovementRepository _movements = new();
    private readonly FakeUnitOfWork _uow = new();

    private static InventoryItem NewItem(string sku = "SKU-1", int quantity = 10)
        => InventoryItem.Create(
            InventoryItemId.New(),
            ProductInfo.Create(sku, "Widget").Value,
            StockLevel.Create(quantity, 5).Value,
            Weight.Create(2, WeightUnit.Kg).Value).Value;

    // ───────────────────── CreateInventoryItem ─────────────────────

    [Fact]
    public async Task Create_ValidCommand_Should_AddAndSave()
    {
        var handler = new CreateInventoryItemCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new CreateInventoryItemCommand(
                "  SKU-1  ", "  Widget  ", " Desc ", 10, 5, 2, "Kg"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.Added.Should().ContainSingle();
        _repo.Added[0].ProductInfo.Sku.Should().Be("SKU-1");
        _repo.Added[0].ProductInfo.Name.Should().Be("Widget");
        _movements.Added.Should().ContainSingle();
        _movements.Added[0].Units.Should().Be(10);
        _movements.Added[0].ResultingQuantity.Should().Be(10);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_DuplicateSku_Should_Fail_WithoutAdding()
    {
        _repo.Seed(NewItem("SKU-1"));
        var handler = new CreateInventoryItemCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new CreateInventoryItemCommand(" sku-1 ", "Widget", null, 1, 0, 1, "Kg"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.DuplicateSku);
        _repo.Added.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_UnknownWeightUnit_Should_Fail_InsteadOfThrowing()
    {
        var handler = new CreateInventoryItemCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new CreateInventoryItemCommand("SKU-1", "Widget", null, 1, 0, 1, "Stone"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WeightErrors.InvalidWeightUnit);
        _repo.Added.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_NumericWeightUnit_Should_Fail()
    {
        var handler = new CreateInventoryItemCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new CreateInventoryItemCommand("SKU-1", "Widget", null, 1, 0, 1, "99"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WeightErrors.InvalidWeightUnit);
    }

    // ───────────────────── Stock mutations ─────────────────────

    [Fact]
    public async Task AddStock_Should_UseTrackedRead_AndPersist()
    {
        var item = NewItem(quantity: 10);
        _repo.Seed(item);
        var handler = new AddStockCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new AddStockCommand(item.Id.Value, 5), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repo.TrackedLookups.Should().Be(1);
        item.StockLevel.Quantity.Should().Be(15);
        _movements.Added.Should().ContainSingle();
        _movements.Added[0].Units.Should().Be(5);
        _movements.Added[0].ResultingQuantity.Should().Be(15);
        _uow.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task AddStock_MissingItem_Should_ReturnNotFound()
    {
        var handler = new AddStockCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new AddStockCommand(Guid.NewGuid(), 5), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryErrors.NotFound);
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task RemoveStock_Insufficient_Should_NotSaveOrMutate()
    {
        var item = NewItem(quantity: 3);
        _repo.Seed(item);
        var handler = new RemoveStockCommandHandler(_repo, _movements, _uow);

        var result = await handler.Handle(
            new RemoveStockCommand(item.Id.Value, 10), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.InsufficientStock);
        item.StockLevel.Quantity.Should().Be(3);
        _movements.Added.Should().BeEmpty();
        _uow.SaveCount.Should().Be(0);
    }

    // ───────────────────── Update weight ─────────────────────

    [Fact]
    public async Task UpdateWeight_LowercaseUnit_Should_Succeed()
    {
        var item = NewItem();
        _repo.Seed(item);
        var handler = new UpdateWeightCommandHandler(_repo, _uow);

        var result = await handler.Handle(
            new UpdateWeightCommand(item.Id.Value, 7, "kg"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.Weight.Value.Should().Be(7);
        item.Weight.Unit.Should().Be(WeightUnit.Kg);
    }

    [Fact]
    public async Task UpdateWeight_UnknownUnit_Should_Fail_WithoutSaving()
    {
        var item = NewItem();
        _repo.Seed(item);
        var handler = new UpdateWeightCommandHandler(_repo, _uow);

        var result = await handler.Handle(
            new UpdateWeightCommand(item.Id.Value, 7, "furlong"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(WeightErrors.InvalidWeightUnit);
        _uow.SaveCount.Should().Be(0);
    }

    // ───────────────────── Update product info ─────────────────────

    [Fact]
    public async Task UpdateProductInfo_ToSkuOfAnotherItem_Should_Fail()
    {
        var item = NewItem("SKU-1");
        _repo.Seed(item);
        _repo.Seed(NewItem("SKU-2"));
        var handler = new UpdateProductInfoCommandHandler(_repo, _uow);

        var result = await handler.Handle(
            new UpdateProductInfoCommand(item.Id.Value, "SKU-2", "Widget", null),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.DuplicateSku);
        item.ProductInfo.Sku.Should().Be("SKU-1");
        _uow.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task UpdateProductInfo_KeepingOwnSku_Should_NotCollideWithItself()
    {
        var item = NewItem("SKU-1");
        _repo.Seed(item);
        var handler = new UpdateProductInfoCommandHandler(_repo, _uow);

        var result = await handler.Handle(
            new UpdateProductInfoCommand(item.Id.Value, "sku-1", "Renamed", "New desc"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        item.ProductInfo.Name.Should().Be("Renamed");
        _uow.SaveCount.Should().Be(1);
    }
}
