using Domain.Inventory.Errors;
using Domain.Inventory.ValueObjects;
using FluentAssertions;

namespace Domain.Tests;

public class InventoryValueObjectTests
{
    // ───────────────────────── ProductInfo ─────────────────────────

    [Fact]
    public void ProductInfo_Should_TrimValues()
    {
        var result = ProductInfo.Create("  SKU-1  ", "  Widget  ", "  Nice widget  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Sku.Should().Be("SKU-1");
        result.Value.Name.Should().Be("Widget");
        result.Value.Description.Should().Be("Nice widget");
    }

    [Fact]
    public void ProductInfo_Should_TreatBlankDescriptionAsNull()
    {
        var result = ProductInfo.Create("SKU-1", "Widget", "   ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Should().BeNull();
    }

    [Fact]
    public void ProductInfo_Should_RejectEmptySku()
    {
        var result = ProductInfo.Create(" ", "Widget");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.EmptySku);
    }

    [Fact]
    public void ProductInfo_Should_RejectSkuLongerThanLimit()
    {
        var result = ProductInfo.Create(new string('S', ProductInfo.MaxSkuLength + 1), "Widget");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.SkuTooLong);
    }

    [Fact]
    public void ProductInfo_Should_RejectNameLongerThanLimit()
    {
        var result = ProductInfo.Create("SKU-1", new string('N', ProductInfo.MaxNameLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.NameTooLong);
    }

    [Fact]
    public void ProductInfo_Should_RejectDescriptionLongerThanLimit()
    {
        var result = ProductInfo.Create(
            "SKU-1",
            "Widget",
            new string('D', ProductInfo.MaxDescriptionLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ProductInfoErrors.DescriptionTooLong);
    }

    [Fact]
    public void ProductInfo_Should_BeEqual_WhenAllComponentsMatch()
    {
        var first = ProductInfo.Create("SKU-1", "Widget", "Desc").Value;
        var second = ProductInfo.Create("SKU-1", "Widget", "Desc").Value;

        first.Should().Be(second);
    }

    [Fact]
    public void ProductInfo_Should_NotBeEqual_WhenDescriptionDiffers()
    {
        var first = ProductInfo.Create("SKU-1", "Widget", "Desc A").Value;
        var second = ProductInfo.Create("SKU-1", "Widget", "Desc B").Value;

        first.Should().NotBe(second);
    }

    // ───────────────────────── StockLevel ─────────────────────────

    [Fact]
    public void StockLevel_Should_RejectNegativeQuantity()
    {
        var result = StockLevel.Create(-1, 5);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.NegativeQuantity);
    }

    [Fact]
    public void StockLevel_Should_RejectNegativeThreshold()
    {
        var result = StockLevel.Create(1, -5);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.NegativeReorderThreshold);
    }

    [Fact]
    public void StockLevel_Add_Should_ReturnNewInstance()
    {
        var stock = StockLevel.Create(10, 5).Value;

        var result = stock.Add(3);

        result.IsSuccess.Should().BeTrue();
        result.Value.Quantity.Should().Be(13);
        stock.Quantity.Should().Be(10); // original untouched
    }

    [Fact]
    public void StockLevel_Add_Should_RejectNonPositiveUnits()
    {
        var stock = StockLevel.Create(10, 5).Value;

        stock.Add(0).Error.Should().Be(StockLevelErrors.InvalidUnits);
    }

    [Fact]
    public void StockLevel_Add_Should_GuardOverflow()
    {
        var stock = StockLevel.Create(int.MaxValue, 0).Value;

        var result = stock.Add(1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.QuantityOverflow);
    }

    [Fact]
    public void StockLevel_Remove_Should_RejectInsufficientStock()
    {
        var stock = StockLevel.Create(3, 0).Value;

        var result = stock.Remove(4);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.InsufficientStock);
    }

    [Fact]
    public void StockLevel_Remove_Should_ReturnNewInstance()
    {
        var stock = StockLevel.Create(10, 5).Value;

        var result = stock.Remove(4);

        result.IsSuccess.Should().BeTrue();
        result.Value.Quantity.Should().Be(6);
        stock.Quantity.Should().Be(10);
    }

    [Fact]
    public void StockLevel_AdjustReorderThreshold_Should_RejectNegative()
    {
        var stock = StockLevel.Create(10, 5).Value;

        var result = stock.AdjustReorderThreshold(-1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(StockLevelErrors.NegativeReorderThreshold);
    }
}
