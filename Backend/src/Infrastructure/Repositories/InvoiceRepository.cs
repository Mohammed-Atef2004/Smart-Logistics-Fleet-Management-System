using Domain.Invoices;
using Domain.Invoices.ValueObjects;
using Infrastructure.Persistence.Data;
using Infrastructure.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public sealed class InvoiceRepository : GenericRepository<Invoice>, IInvoiceRepository
    {
        public InvoiceRepository(AppDbContext context) : base(context)
        {
        }

        /// <summary>
        /// Tracked lookup for write flows. The generic <c>EntityQuery</c> is
        /// AsNoTracking, so an update through that root would be lost. Owned
        /// invoice items are loaded together with the aggregate.
        /// </summary>
        public Task<Invoice?> GetByIdAsync(
            InvoiceId id,
            CancellationToken cancellationToken = default)
            => _dbSet.SingleOrDefaultAsync(invoice => invoice.Id == id, cancellationToken);

        // Interface signature (no predicate) differs from GenericRepository<T>.CountAsync(predicate)
        public Task<int> CountAsync() => _context.Invoices.CountAsync();
    }
}
