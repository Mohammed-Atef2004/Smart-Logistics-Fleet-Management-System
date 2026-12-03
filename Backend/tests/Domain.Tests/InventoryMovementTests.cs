using Domain.Inventory;
using Domain.Inventory.Enums;
using Domain.Inventory.Errors;
using FluentAssertions;

namespace Domain.Tests.Inventory;

/// <summary>
/// The movement history is the demand-forecasting input. These tests pin the
/// invariants that keep it trustworthy: positive magnitudes, a non-negative
/// resulting snapshot and a bounded, trimmed reason.
/// </summary>
public class InventoryMovementTests
{
    private static readonly Guid ItemId = Guid.NewGuid();

    [Fact]
    public void Create_Should_Record_Movement()
    {
        var result = InventoryMovement.Create(
            ItemId, InventoryMovementType.StockRemoved, 4, 6, "  Picked  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.InventoryItemId.Should().Be(ItemId);
        result.Value.Type.Should().Be(InventoryMovementType.StockRemoved);
        result.Value.Units.Should().Be(4);
        result.Value.ResultingQuantity.Should().Be(6);
        result.Value.Reason.Should().Be("Picked");
        result.Value.OccurredAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Create_Blank_Reason_Should_Become_Null()
    {
        var result = InventoryMovement.Create(
            ItemId, InventoryMovementType.StockAdded, 4, 6, "   ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Reason.Should().BeNull();
    }

    [Fact]
    public void Create_Should_Reject_Empty_Item()
    {
        var result = InventoryMovement.Create(
            Guid.Empty, InventoryMovementType.StockAdded, 1, 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryMovementErrors.InvalidItem);
    }

    [Fact]
    public void Create_Should_Reject_Undefined_Type()
    {
        var result = InventoryMovement.Create(
            ItemId, (InventoryMovementType)99, 1, 1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryMovementErrors.InvalidType);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_Should_Reject_Non_Positive_Units(int units)
    {
        var result = InventoryMovement.Create(
            ItemId, InventoryMovementType.StockAdded, units, 5);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryMovementErrors.InvalidUnits);
    }

    [Fact]
    public void Create_Should_Reject_Negative_Resulting_Quantity()
    {
        var result = InventoryMovement.Create(
            ItemId, InventoryMovementType.StockRemoved, 2, -1);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryMovementErrors.InvalidResultingQuantity);
    }

    [Fact]
    public void Create_Should_Reject_Overlong_Reason()
    {
        var result = InventoryMovement.Create(
            ItemId,
            InventoryMovementType.StockRemoved,
            1,
            1,
            new string('x', InventoryMovement.MaxReasonLength + 1));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(InventoryMovementErrors.ReasonTooLong);
    }
}
