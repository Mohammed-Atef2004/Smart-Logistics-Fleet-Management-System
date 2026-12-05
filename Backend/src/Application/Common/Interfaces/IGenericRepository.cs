namespace Application.Common.Interfaces;

/// <summary>
/// Generic persistence contract for aggregate repositories.
/// Owned by the Application layer; implemented by Infrastructure.
/// </summary>
public interface IGenericRepository<T> where T : class
{
    /// <summary>
    /// Deferred, <c>AsNoTracking</c> query root for read-side composition.
    /// Handlers that mutate the aggregate must go through a repository
    /// <c>GetByIdAsync</c> (tracked) instead, otherwise the change is silently
    /// discarded on SaveChanges.
    /// </summary>
    IQueryable<T> EntityQuery { get; }

    // Basic persistence
    Task AddAsync(T entity);
    void Update(T entity);
    void Delete(T entity);
}