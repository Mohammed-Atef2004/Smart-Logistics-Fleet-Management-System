namespace Domain.Inventory;

/// <summary>
/// Append-only stock-movement history used by demand forecasting. Reads are
/// no-tracking; there is deliberately no update or delete operation.
/// </summary>
public interface IInventoryMovementRepository
{
    IQueryable<InventoryMovement> EntityQuery { get; }

    Task AddAsync(InventoryMovement movement, CancellationToken cancellationToken = default);

    /// <summary>Movements for one item since a cutoff, oldest first.</summary>
    Task<IReadOnlyList<InventoryMovement>> GetForItemAsync(
        Guid inventoryItemId,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);

    /// <summary>All movements since a cutoff, used for fleet-wide reorder scans.</summary>
    Task<IReadOnlyList<InventoryMovement>> GetSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);
}
