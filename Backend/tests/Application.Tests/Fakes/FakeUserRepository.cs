using Domain.Users;
using Domain.Users.ValueObjects;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory IUserRepository for handler tests. Users are tracked so the
/// tests can assert on aggregate state transitions after a handler runs.
/// </summary>
public sealed class FakeUserRepository : IUserRepository
{
    private readonly Dictionary<Guid, User> _users = [];

    /// <summary>Entities passed to Update(), so tests can check it was called.</summary>
    public List<User> Updated { get; } = [];

    /// <summary>Entities passed to AddAsync().</summary>
    public List<User> Added { get; } = [];

    public FakeUserRepository(params User[] seed)
    {
        foreach (var user in seed)
            _users[user.Id] = user;
    }

    public Task<User?> GetByEmailAsync(Email email, CancellationToken ct = default)
        => Task.FromResult(_users.Values.FirstOrDefault(u => u.Email.Value == email.Value));

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_users.GetValueOrDefault(id));

    public Task<bool> ExistsByEmailAsync(Email email, CancellationToken ct = default)
        => Task.FromResult(_users.Values.Any(u => u.Email.Value == email.Value));

    public Task<bool> ExistsByUsernameAsync(Username username, CancellationToken ct = default)
        => Task.FromResult(_users.Values.Any(u => u.Username.Value == username.Value));

    public Task<IReadOnlyList<User>> GetByRoleAsync(UserRole role, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<User>>(
            _users.Values.Where(u => u.Role == role && !u.IsDeleted).ToList());

    public Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search = null,
        UserRole? role = null,
        bool? isActive = null,
        bool? isDeleted = null,
        CancellationToken ct = default)
    {
        IEnumerable<User> query = _users.Values;

        if (isDeleted.HasValue)
            query = query.Where(u => u.IsDeleted == isDeleted.Value);
        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);
        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.Email.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                || u.Username.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                || u.FullName.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderByDescending(u => u.RegisteredAt).ToList();
        var items = ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult<(IReadOnlyList<User>, int)>((items, ordered.Count));
    }

    public Task AddAsync(User entity)
    {
        _users[entity.Id] = entity;
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(User entity) => Updated.Add(entity);

    public void Delete(User entity) => _users.Remove(entity.Id);
}
