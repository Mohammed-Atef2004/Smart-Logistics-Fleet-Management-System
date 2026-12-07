using Domain.Users.ValueObjects;

namespace Domain.Users;

/// <summary>
/// Repository contract for the User aggregate.
/// Owned by the Domain (classic DDD); implemented by Infrastructure.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Tracked lookup. Login and the admin commands mutate the returned
    /// aggregate (lockout counters, role, active flag) and rely on SaveChanges
    /// persisting the change, so it must not be AsNoTracking.
    /// </summary>
    Task<User?> GetByEmailAsync(Email email, CancellationToken ct = default);

    /// <summary>Tracked lookup for write flows; see <see cref="GetByEmailAsync"/>.</summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct = default);
    Task<bool> ExistsByUsernameAsync(Username username, CancellationToken ct = default);

    /// <summary>Returns the non-deleted users that currently hold <paramref name="role"/>.</summary>
    Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken ct = default);

    /// <summary>
    /// Read-side page for the admin directory. Filters are optional; a null
    /// <paramref name="isDeleted"/> means "either state", while
    /// <paramref name="search"/> matches email, username or full name.
    /// </summary>
    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search = null,
        UserRole? role = null,
        bool? isActive = null,
        bool? isDeleted = null,
        CancellationToken ct = default);

    Task AddAsync(User entity);
    void Update(User entity);
    void Delete(User entity);
}
