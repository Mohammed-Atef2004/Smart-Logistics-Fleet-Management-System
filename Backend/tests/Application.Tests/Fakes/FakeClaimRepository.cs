using Domain.Claims;
using Domain.Claims.ValueObjects;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IClaimRepository"/> for handler tests. Entities are
/// stored and returned by reference so tests can assert on aggregate state
/// after a handler runs.
/// </summary>
public sealed class FakeClaimRepository : IClaimRepository
{
    private readonly Dictionary<Guid, InsuranceClaim> _claims = [];

    public List<InsuranceClaim> Added { get; } = [];

    public List<InsuranceClaim> Updated { get; } = [];

    public int TrackedLookups { get; private set; }

    public IQueryable<InsuranceClaim> EntityQuery => _claims.Values.AsAsyncQueryable();

    public FakeClaimRepository(params InsuranceClaim[] seed)
    {
        foreach (var claim in seed)
            _claims[claim.Id.Value] = claim;
    }

    public void Seed(InsuranceClaim claim) => _claims[claim.Id.Value] = claim;

    public Task<InsuranceClaim?> GetByIdAsync(
        ClaimId id,
        CancellationToken cancellationToken = default)
    {
        TrackedLookups++;
        return Task.FromResult(_claims.TryGetValue(id.Value, out var claim) ? claim : null);
    }

    public Task AddAsync(InsuranceClaim entity)
    {
        _claims[entity.Id.Value] = entity;
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(InsuranceClaim entity)
    {
        _claims[entity.Id.Value] = entity;
        Updated.Add(entity);
    }
}
