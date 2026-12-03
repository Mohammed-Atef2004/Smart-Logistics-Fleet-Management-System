using Domain.Warehouse;
using Domain.Warehouse.ValueObjects;
using Infrastructure.Persistence.Data;
using Infrastructure.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public sealed class WarehouseRepository
        : GenericRepository<Warehouse>, IWarehouseRepository
    {
        public WarehouseRepository(AppDbContext appDbContext) : base(appDbContext) { }

        /// <summary>
        /// Tracked lookup for write flows. Storage locations are an owned
        /// collection, so EF loads them together with the aggregate.
        /// </summary>
        public Task<Warehouse?> GetByIdAsync(
            WarehouseId id,
            CancellationToken cancellationToken = default)
            => _dbSet.SingleOrDefaultAsync(w => w.Id == id, cancellationToken);

        public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default)
        {
            var normalized = name.ToLower();
            return _dbSet.AsNoTracking()
                .AnyAsync(w => w.Name.ToLower() == normalized, cancellationToken);
        }
    }
}
