using Domain.Warehouse;
using Domain.Warehouse.ValueObjects;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IWarehouseRepository"/> for handler tests.
/// <see cref="TrackedLookups"/> lets a test assert that a write handler used
/// the tracked read instead of the no-tracking query root.
/// </summary>
public sealed class FakeWarehouseRepository : IWarehouseRepository
{
    private readonly Dictionary<Guid, Warehouse> _warehouses = [];

    public List<Warehouse> Added { get; } = [];

    public int TrackedLookups { get; private set; }

    public IQueryable<Warehouse> EntityQuery => _warehouses.Values.AsAsyncQueryable();

    public FakeWarehouseRepository(params Warehouse[] seed)
    {
        foreach (var warehouse in seed)
            _warehouses[warehouse.Id.Id] = warehouse;
    }

    public void Seed(Warehouse warehouse) => _warehouses[warehouse.Id.Id] = warehouse;

    public Task<Warehouse?> GetByIdAsync(
        WarehouseId id,
        CancellationToken cancellationToken = default)
    {
        TrackedLookups++;
        return Task.FromResult(_warehouses.TryGetValue(id.Id, out var warehouse) ? warehouse : null);
    }

    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default)
        => Task.FromResult(_warehouses.Values.Any(w =>
            string.Equals(w.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(Warehouse entity)
    {
        _warehouses[entity.Id.Id] = entity;
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Warehouse entity) => _warehouses[entity.Id.Id] = entity;
}
