using Domain.Claims.ValueObjects;

namespace Domain.Claims;

/// <summary>
/// Repository contract for the InsuranceClaim aggregate.
/// Owned by the Domain (classic DDD); implemented by Infrastructure.
/// </summary>
public interface IClaimRepository
{
    /// <summary>Deferred query root for read-side composition (no tracking).</summary>
    IQueryable<InsuranceClaim> EntityQuery { get; }

    /// <summary>
    /// Tracked lookup for write flows. <see cref="EntityQuery"/> is
    /// AsNoTracking, so handlers that mutate the aggregate must use this.
    /// Items are auto-included by the EF configuration.
    /// </summary>
    Task<InsuranceClaim?> GetByIdAsync(
        ClaimId id,
        CancellationToken cancellationToken = default);

    Task AddAsync(InsuranceClaim entity);

    void Update(InsuranceClaim entity);
}
