using Domain.Claims;
using Domain.Claims.Enums;
using Domain.Claims.ValueObjects;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure.Repositories;

public sealed class ClaimRepository : IClaimRepository
{
    private readonly AppDbContext _context;

    public ClaimRepository(AppDbContext context) => _context = context;

    /// <summary>Read-side query root. Tracking is opt-in via <see cref="GetByIdAsync"/>.</summary>
    public IQueryable<InsuranceClaim> EntityQuery => _context.InsuranceClaims.AsNoTracking();

    public async Task<InsuranceClaim?> GetByIdAsync(
        ClaimId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceClaims
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<InsuranceClaim?> GetByClaimNumberAsync(
        ClaimNumber claimNumber,
        CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceClaims
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ClaimNumber == claimNumber, cancellationToken);
    }

    public async Task<IReadOnlyList<InsuranceClaim>> GetByShipmentIdAsync(
        Guid shipmentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceClaims
            .AsNoTracking()
            .Where(c => c.ShipmentId == shipmentId)
            .OrderByDescending(c => c.SubmittedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InsuranceClaim>> GetByCustomerIdAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceClaims
            .AsNoTracking()
            .Where(c => c.CustomerId == customerId)
            .OrderByDescending(c => c.SubmittedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InsuranceClaim>> GetByStatusAsync(
        ClaimStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.InsuranceClaims
            .AsNoTracking()
            .Where(c => c.Status == status)
            .OrderBy(c => c.SubmittedAt)  // oldest first (FIFO review)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(InsuranceClaim entity)
        => _context.InsuranceClaims.AddAsync(entity).AsTask();

    public void Update(InsuranceClaim entity)
        => _context.InsuranceClaims.Update(entity);

    public void Delete(InsuranceClaim entity)
        => _context.InsuranceClaims.Remove(entity);

    public Task<int> CountAsync(Expression<Func<InsuranceClaim, bool>>? predicate = null)
    {
        var query = _context.InsuranceClaims.AsNoTracking();

        return predicate is null
            ? query.CountAsync()
            : query.CountAsync(predicate);
    }
}
