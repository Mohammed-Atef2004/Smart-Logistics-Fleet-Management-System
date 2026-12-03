using Domain.Inventory;
using Domain.Inventory.ValueObjects;
using Infrastructure.Persistence.Data;
using Infrastructure.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public sealed class InventoryItemRepository
        : GenericRepository<InventoryItem>, IInventoryItemRepository
    {
        public InventoryItemRepository(AppDbContext appDbContext) : base(appDbContext) { }

        /// <summary>
        /// Tracked lookup for write flows. The generic <c>EntityQuery</c> is
        /// AsNoTracking, so an update through that root would be lost.
        /// </summary>
        public Task<InventoryItem?> GetByIdAsync(
            InventoryItemId id,
            CancellationToken cancellationToken = default)
            => _dbSet.SingleOrDefaultAsync(i => i.Id == id, cancellationToken);

        public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken = default)
            => _dbSet.AsNoTracking().AnyAsync(i => i.ProductInfo.Sku == sku, cancellationToken);
    }
}
