using Application.Features.Claims.DTOs;
using Domain.Claims;
using Domain.Claims.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Claims.Queries.GetClaimsByStatus;

public record GetClaimsByStatusQuery(ClaimStatus Status)
    : IRequest<Result<IReadOnlyList<ClaimSummaryDto>>>;

public sealed class GetClaimsByStatusQueryHandler
    : IRequestHandler<GetClaimsByStatusQuery, Result<IReadOnlyList<ClaimSummaryDto>>>
{
    private readonly IClaimRepository _claimRepository;

    public GetClaimsByStatusQueryHandler(IClaimRepository claimRepository)
    {
        _claimRepository = claimRepository;
    }

    public async Task<Result<IReadOnlyList<ClaimSummaryDto>>> Handle(
        GetClaimsByStatusQuery request,
        CancellationToken cancellationToken)
    {
        var claims = await _claimRepository.EntityQuery
            .Where(x => x.Status == request.Status)
            .OrderBy(c => c.SubmittedAt)
            .ToListAsync(cancellationToken);

        var response = claims
            .Select(c => new ClaimSummaryDto(
                c.Id.Value,
                c.ClaimNumber.Value,
                c.ShipmentId,
                c.CustomerId,
                c.Status.ToString(),
                c.ClaimAmount.Value,
                c.ClaimAmount.Currency,
                c.SubmittedAt))
            .ToList();

        return Result<IReadOnlyList<ClaimSummaryDto>>.Success(response);
    }
}
