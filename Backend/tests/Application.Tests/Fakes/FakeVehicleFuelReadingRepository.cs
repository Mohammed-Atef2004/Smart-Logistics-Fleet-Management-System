using Domain.Vehicles;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory append-only fuel-reading history for handler tests.
/// </summary>
public sealed class FakeVehicleFuelReadingRepository : IVehicleFuelReadingRepository
{
    private readonly List<VehicleFuelReading> _readings = [];

    public List<VehicleFuelReading> Added { get; } = [];

    public IQueryable<VehicleFuelReading> EntityQuery => _readings.AsQueryable();

    public FakeVehicleFuelReadingRepository(params VehicleFuelReading[] seed)
        => _readings.AddRange(seed);

    public void Seed(VehicleFuelReading reading) => _readings.Add(reading);

    public Task AddAsync(
        VehicleFuelReading reading,
        CancellationToken cancellationToken = default)
    {
        _readings.Add(reading);
        Added.Add(reading);
        return Task.CompletedTask;
    }

    public Task<VehicleFuelReading?> GetLatestAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(_readings
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.RecordedAt)
            .FirstOrDefault());

    public Task<IReadOnlyList<VehicleFuelReading>> GetRecentAsync(
        Guid vehicleId,
        int take,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<VehicleFuelReading>>(_readings
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.RecordedAt)
            .Take(take)
            .ToList());

    public Task<IReadOnlyList<VehicleFuelReading>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<VehicleFuelReading>>(_readings
            .Where(r => r.RecordedAt >= sinceUtc)
            .OrderBy(r => r.RecordedAt)
            .ToList());
}
