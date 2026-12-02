namespace Domain.Vehicles;

/// <summary>
/// Read/append contract for the fuel-reading history. Reads are no-tracking;
/// the table is append-only, so there is no update or delete operation.
/// </summary>
public interface IVehicleFuelReadingRepository
{
    IQueryable<VehicleFuelReading> EntityQuery { get; }

    Task AddAsync(VehicleFuelReading reading, CancellationToken cancellationToken = default);

    /// <summary>Latest reading for a vehicle, used to derive the next delta.</summary>
    Task<VehicleFuelReading?> GetLatestAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default);

    /// <summary>Most recent readings for one vehicle, newest first.</summary>
    Task<IReadOnlyList<VehicleFuelReading>> GetRecentAsync(
        Guid vehicleId,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>All readings since a cutoff, used for fleet-wide anomaly scans.</summary>
    Task<IReadOnlyList<VehicleFuelReading>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);
}
