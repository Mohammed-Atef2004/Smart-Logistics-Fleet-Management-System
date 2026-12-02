using Domain.SharedKernel;
using Domain.Vehicles.Errors;

namespace Domain.Vehicles;

/// <summary>
/// Append-only fuel reading. The Vehicle aggregate keeps only the latest
/// reading; anomaly detection needs the trend, so every recording is also
/// written here with the distance and consumption derived from the previous
/// reading.
///
/// This is a history record, not an aggregate root: it has no behaviour beyond
/// creation and is never mutated.
/// </summary>
public sealed class VehicleFuelReading : Entity<Guid>
{
    public Guid VehicleId { get; private set; }
    public decimal Liters { get; private set; }
    public decimal OdometerReading { get; private set; }

    /// <summary>Distance since the previous reading, or null for the first one.</summary>
    public decimal? DistanceSinceLastReadingKm { get; private set; }

    /// <summary>Computed litres per 100 km, or null when it cannot be derived.</summary>
    public decimal? LitersPer100Km { get; private set; }

    public DateTime RecordedAt { get; private set; }

    private VehicleFuelReading() { } // EF Core

    private VehicleFuelReading(
        Guid vehicleId,
        decimal liters,
        decimal odometerReading,
        decimal? distanceSinceLastReadingKm,
        decimal? litersPer100Km,
        DateTime recordedAt)
    {
        Id = Guid.NewGuid();
        VehicleId = vehicleId;
        Liters = liters;
        OdometerReading = odometerReading;
        DistanceSinceLastReadingKm = distanceSinceLastReadingKm;
        LitersPer100Km = litersPer100Km;
        RecordedAt = recordedAt;
    }

    public static Result<VehicleFuelReading> Create(
        Guid vehicleId,
        decimal liters,
        decimal odometerReading,
        decimal? previousOdometerReading = null,
        DateTime? recordedAt = null)
    {
        if (vehicleId == Guid.Empty)
            return Result<VehicleFuelReading>.Failure(FuelReadingErrors.InvalidVehicle);

        if (liters <= 0)
            return Result<VehicleFuelReading>.Failure(FuelReadingErrors.InvalidLiters);

        if (odometerReading <= 0)
            return Result<VehicleFuelReading>.Failure(FuelReadingErrors.InvalidOdometer);

        decimal? distance = null;
        decimal? litersPer100Km = null;

        if (previousOdometerReading.HasValue)
        {
            if (odometerReading < previousOdometerReading.Value)
                return Result<VehicleFuelReading>.Failure(FuelReadingErrors.OdometerRolledBack);

            distance = odometerReading - previousOdometerReading.Value;

            if (distance > 0)
            {
                litersPer100Km = Math.Round(
                    liters / distance.Value * 100m,
                    2,
                    MidpointRounding.AwayFromZero);
            }
        }

        var timestamp = recordedAt ?? DateTime.UtcNow;

        return Result<VehicleFuelReading>.Success(
            new VehicleFuelReading(
                vehicleId,
                liters,
                odometerReading,
                distance,
                litersPer100Km,
                timestamp));
    }
}
