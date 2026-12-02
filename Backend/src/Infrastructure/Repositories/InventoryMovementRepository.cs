using Domain.Inventory;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Append-only stock-movement history. Reads are no-tracking; only inserts are
/// exposed because a historical movement must never be rewritten.
/// </summary>
public sealed class InventoryMovementRepository : IInventoryMovementRepository
{
    private readonly AppDbContext _context;

    public InventoryMovementRepository(AppDbContext context)
    {
        _context = context;
    }

    public IQueryable<InventoryMovement> EntityQuery =>
        _context.InventoryMovements.AsNoTracking();

    public async Task AddAsync(
        InventoryMovement movement,
        CancellationToken cancellationToken = default)
    {
        await _context.InventoryMovements.AddAsync(movement, cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryMovement>> GetForItemAsync(
        Guid inventoryItemId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => await _context.InventoryMovements
            .AsNoTracking()
            .Where(m => m.InventoryItemId == inventoryItemId && m.OccurredAt >= sinceUtc)
            .OrderBy(m => m.OccurredAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InventoryMovement>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => await _context.InventoryMovements
            .AsNoTracking()
            .Where(m => m.OccurredAt >= sinceUtc)
            .OrderBy(m => m.OccurredAt)
            .ToListAsync(cancellationToken);
}
