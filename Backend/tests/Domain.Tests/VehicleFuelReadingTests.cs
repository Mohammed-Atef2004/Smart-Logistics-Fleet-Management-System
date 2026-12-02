using Domain.Vehicles;
using Domain.Vehicles.Errors;
using FluentAssertions;

namespace Domain.Tests.Vehicles;

/// <summary>
/// The fuel-reading history is what makes trend-based anomaly detection
/// possible. These tests pin the delta and consumption maths and the guards
/// that stop a bad reading from entering the history.
/// </summary>
public class VehicleFuelReadingTests
{
    private static readonly Guid VehicleId = Guid.NewGuid();

    [Fact]
    public void Create_FirstReading_Should_Not_Derive_Consumption()
    {
        var result = VehicleFuelReading.Create(VehicleId, 40m, 10_000m);

        result.IsSuccess.Should().BeTrue();
        result.Value.DistanceSinceLastReadingKm.Should().BeNull();
        result.Value.LitersPer100Km.Should().BeNull();
        result.Value.RecordedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Create_SecondReading_Should_Derive_Distance_And_Consumption()
    {
        var result = VehicleFuelReading.Create(VehicleId, 30m, 10_500m, previousOdometerReading: 10_000m);

        result.IsSuccess.Should().BeTrue();
        result.Value.DistanceSinceLastReadingKm.Should().Be(500m);
        result.Value.LitersPer100Km.Should().Be(6m);
    }

    [Fact]
    public void Create_Should_Round_Consumption_To_Two_Decimals()
    {
        var result = VehicleFuelReading.Create(VehicleId, 33.333m, 1_000m, previousOdometerReading: 0m);

        result.IsSuccess.Should().BeTrue();
        result.Value.LitersPer100Km.Should().Be(3.33m);
    }

    [Fact]
    public void Create_Same_Odometer_Should_Keep_Consumption_Null()
    {
        var result = VehicleFuelReading.Create(VehicleId, 20m, 10_000m, previousOdometerReading: 10_000m);

        result.IsSuccess.Should().BeTrue();
        result.Value.DistanceSinceLastReadingKm.Should().Be(0m);
        result.Value.LitersPer100Km.Should().BeNull();
    }

    [Theory]
    [InlineData(0, 100, "FuelReading.InvalidLiters")]
    [InlineData(-1, 100, "FuelReading.InvalidLiters")]
    [InlineData(10, 0, "FuelReading.InvalidOdometer")]
    [InlineData(10, -5, "FuelReading.InvalidOdometer")]
    public void Create_Should_Reject_Non_Positive_Numbers(decimal liters, decimal odometer, string code)
    {
        var result = VehicleFuelReading.Create(VehicleId, liters, odometer);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public void Create_Should_Reject_Empty_Vehicle()
    {
        var result = VehicleFuelReading.Create(Guid.Empty, 10m, 100m);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(FuelReadingErrors.InvalidVehicle);
    }

    [Fact]
    public void Create_Should_Reject_Rolled_Back_Odometer()
    {
        var result = VehicleFuelReading.Create(VehicleId, 10m, 900m, previousOdometerReading: 1_000m);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(FuelReadingErrors.OdometerRolledBack);
    }
}
