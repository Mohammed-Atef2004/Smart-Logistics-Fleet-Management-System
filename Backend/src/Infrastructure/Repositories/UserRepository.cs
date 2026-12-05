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
}
