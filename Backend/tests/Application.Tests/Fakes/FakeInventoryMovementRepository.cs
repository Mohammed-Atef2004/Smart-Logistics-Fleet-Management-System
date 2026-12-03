using Domain.Inventory;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory append-only stock-movement history for handler tests.
/// </summary>
public sealed class FakeInventoryMovementRepository : IInventoryMovementRepository
{
    private readonly List<InventoryMovement> _movements = [];

    public List<InventoryMovement> Added { get; } = [];

    public IQueryable<InventoryMovement> EntityQuery => _movements.AsQueryable();

    public FakeInventoryMovementRepository(params InventoryMovement[] seed)
        => _movements.AddRange(seed);

    public void Seed(InventoryMovement movement) => _movements.Add(movement);

    public Task AddAsync(
        InventoryMovement movement,
        CancellationToken cancellationToken = default)
    {
        _movements.Add(movement);
        Added.Add(movement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<InventoryMovement>> GetForItemAsync(
        Guid inventoryItemId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<InventoryMovement>>(_movements
            .Where(m => m.InventoryItemId == inventoryItemId && m.OccurredAt >= sinceUtc)
            .OrderBy(m => m.OccurredAt)
            .ToList());

    public Task<IReadOnlyList<InventoryMovement>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<InventoryMovement>>(_movements
            .Where(m => m.OccurredAt >= sinceUtc)
            .OrderBy(m => m.OccurredAt)
            .ToList());
}
