using Application.Common.Interfaces;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Shared
{


    /// <summary>
    /// Shared EF Core implementation of <see cref="IGenericRepository{T}"/>.
    /// The read root is always <c>AsNoTracking</c>; concrete repositories
    /// expose a tracked <c>GetByIdAsync</c> for write flows.
    /// </summary>
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        // Read-side root: never tracked. Write flows use GetByIdAsync.
        public virtual IQueryable<T> EntityQuery => _dbSet.AsNoTracking();

        public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

        public void Update(T entity) => _dbSet.Update(entity);

        public void Delete(T entity) => _dbSet.Remove(entity);
    }
}
