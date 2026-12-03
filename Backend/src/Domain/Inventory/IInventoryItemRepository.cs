using Domain.Inventory.ValueObjects;

namespace Domain.Inventory;

/// <summary>
/// Repository contract for the InventoryItem aggregate.
/// Owned by the Domain (classic DDD); implemented by Infrastructure.
/// </summary>
public interface IInventoryItemRepository
{
    /// <summary>Deferred query root for read-side composition.</summary>
    IQueryable<InventoryItem> EntityQuery { get; }

    /// <summary>
    /// Tracked lookup for write flows. <see cref="EntityQuery"/> is
    /// AsNoTracking, so handlers that mutate the aggregate must use this.
    /// </summary>
    Task<InventoryItem?> GetByIdAsync(
        InventoryItemId id,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether an item with the same SKU already exists.</summary>
    Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default);

    Task AddAsync(InventoryItem entity);
    void Update(InventoryItem entity);
}
