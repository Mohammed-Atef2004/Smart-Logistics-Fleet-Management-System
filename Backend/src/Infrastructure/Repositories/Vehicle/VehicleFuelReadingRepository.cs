using Domain.Vehicles;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Append-only fuel-reading history. Reads are no-tracking; only inserts are
/// exposed because a historical measurement must never be rewritten.
/// </summary>
public sealed class VehicleFuelReadingRepository : IVehicleFuelReadingRepository
{
    private readonly AppDbContext _context;

    public VehicleFuelReadingRepository(AppDbContext context)
    {
        _context = context;
    }

    public IQueryable<VehicleFuelReading> EntityQuery =>
        _context.VehicleFuelReadings.AsNoTracking();

    public async Task AddAsync(
        VehicleFuelReading reading,
        CancellationToken cancellationToken = default)
    {
        await _context.VehicleFuelReadings.AddAsync(reading, cancellationToken);
    }

    public Task<VehicleFuelReading?> GetLatestAsync(
        Guid vehicleId,
        CancellationToken cancellationToken = default)
        => _context.VehicleFuelReadings
            .AsNoTracking()
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.RecordedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<VehicleFuelReading>> GetRecentAsync(
        Guid vehicleId,
        int take,
        CancellationToken cancellationToken = default)
        => await _context.VehicleFuelReadings
            .AsNoTracking()
            .Where(r => r.VehicleId == vehicleId)
            .OrderByDescending(r => r.RecordedAt)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<VehicleFuelReading>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => await _context.VehicleFuelReadings
            .AsNoTracking()
            .Where(r => r.RecordedAt >= sinceUtc)
            .OrderBy(r => r.RecordedAt)
            .ToListAsync(cancellationToken);
}
