using Domain.Users;
using Domain.Users.ValueObjects;
using Infrastructure.Persistence.Data;
using Infrastructure.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class UserRepository : GenericRepository<User>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context)
    {
    }

    // The three lookups below stay tracked on purpose: login and the admin
    // commands mutate the returned aggregate and persist it through
    // IUnitOfWork. The generic EntityQuery is AsNoTracking for read flows.

    public Task<User?> GetByEmailAsync(Email email, CancellationToken ct = default)
        // Compare the value object directly; EF applies the configured value
        // converter, so no manual normalization is needed.
        => _dbSet.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _dbSet.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct = default)
        => _dbSet.AsNoTracking().AnyAsync(u => u.Email == email, ct);

    public Task<bool> ExistsByUsernameAsync(Username username, CancellationToken ct = default)
        => _dbSet.AsNoTracking().AnyAsync(u => u.Username == username, ct);

    public async Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken ct = default)
        => await _dbSet
            .AsNoTracking()
            .Where(u => u.Role == role && !u.IsDeleted)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search = null,
        UserRole? role = null,
        bool? isActive = null,
        bool? isDeleted = null,
        CancellationToken ct = default)
    {
        var query = _dbSet.AsNoTracking().AsQueryable();

        if (isDeleted.HasValue)
            query = query.Where(u => u.IsDeleted == isDeleted.Value);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            // Email/Username are value objects with string converters, which
            // EF cannot translate through Contains(). Search the Identity
            // mirror (plain string columns) and match on IdentityId instead.
            var identityMatches = _context.Users
                .Where(a => (a.Email != null && a.Email.Contains(term))
                         || (a.UserName != null && a.UserName.Contains(term)))
                .Select(a => a.Id);

            query = query.Where(u =>
                identityMatches.Contains(u.IdentityId)
                || u.FullName.FirstName.Contains(term)
                || u.FullName.LastName.Contains(term));
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(u => u.RegisteredAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }
}
