using Domain.Warehouse.ValueObjects;

namespace Domain.Warehouse;

/// <summary>
/// Repository contract for the Warehouse aggregate.
/// Owned by the Domain (classic DDD); implemented by Infrastructure.
/// </summary>
public interface IWarehouseRepository
{
    /// <summary>Deferred query root for read-side composition.</summary>
    IQueryable<Warehouse> EntityQuery { get; }

    /// <summary>
    /// Tracked lookup for write flows. <see cref="EntityQuery"/> is
    /// AsNoTracking, so handlers that mutate the aggregate must use this.
    /// Storage locations are loaded with the warehouse.
    /// </summary>
    Task<Warehouse?> GetByIdAsync(
        WarehouseId id,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether a warehouse with the same name already exists.</summary>
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default);

    Task AddAsync(Warehouse entity);
    void Update(Warehouse entity);
}
