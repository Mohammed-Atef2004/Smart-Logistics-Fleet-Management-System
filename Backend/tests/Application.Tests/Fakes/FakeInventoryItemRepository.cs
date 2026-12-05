using Domain.Inventory;
using Domain.Inventory.ValueObjects;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IInventoryItemRepository"/> for handler tests.
/// <see cref="EntityQuery"/> deliberately returns the same tracked instances,
/// but <see cref="TrackedLookups"/> lets a test assert that a write handler
/// used the tracked read instead of the no-tracking query root.
/// </summary>
public sealed class FakeInventoryItemRepository : IInventoryItemRepository
{
    private readonly Dictionary<Guid, InventoryItem> _items = [];

    public List<InventoryItem> Added { get; } = [];

    public int TrackedLookups { get; private set; }

    public IQueryable<InventoryItem> EntityQuery => _items.Values.AsAsyncQueryable();

    public FakeInventoryItemRepository(params InventoryItem[] seed)
    {
        foreach (var item in seed)
            _items[item.Id.Value] = item;
    }

    public void Seed(InventoryItem item) => _items[item.Id.Value] = item;

    public Task<InventoryItem?> GetByIdAsync(
        InventoryItemId id,
        CancellationToken cancellationToken = default)
    {
        TrackedLookups++;
        return Task.FromResult(_items.TryGetValue(id.Value, out var item) ? item : null);
    }

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default)
        => Task.FromResult(_items.Values.Any(i =>
            string.Equals(i.ProductInfo.Sku, sku, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(InventoryItem entity)
    {
        _items[entity.Id.Value] = entity;
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(InventoryItem entity) => _items[entity.Id.Value] = entity;
}
