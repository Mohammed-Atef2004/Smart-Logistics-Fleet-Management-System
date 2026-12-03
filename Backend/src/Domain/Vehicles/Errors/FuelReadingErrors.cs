using Domain.SharedKernel;

namespace Domain.Vehicles.Errors;

public static class FuelReadingErrors
{
    public static readonly Error InvalidVehicle =
        new("FuelReading.InvalidVehicle", "A valid vehicle identifier is required.");

    public static readonly Error InvalidLiters =
        new("FuelReading.InvalidLiters", "Fuel litres must be greater than zero.");

    public static readonly Error InvalidOdometer =
        new("FuelReading.InvalidOdometer", "Odometer reading must be greater than zero.");

    public static readonly Error OdometerRolledBack =
        new("FuelReading.OdometerRolledBack", "Odometer reading cannot be lower than the previous reading.");
}
