using Application.Features.Claims.DTOs;
using Domain.Claims;
using Domain.Claims.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Claims.Queries.GetPendingClaims;

public record GetPendingClaimsQuery(int PageNumber = 1, int PageSize = 20)
    : IRequest<Result<PagedResult<ClaimSummaryDto>>>;

public sealed class GetPendingClaimsQueryHandler
    : IRequestHandler<GetPendingClaimsQuery, Result<PagedResult<ClaimSummaryDto>>>
{
    private readonly IClaimRepository _claimRepository;

    public GetPendingClaimsQueryHandler(IClaimRepository claimRepository)
    {
        _claimRepository = claimRepository;
    }

    public async Task<Result<PagedResult<ClaimSummaryDto>>> Handle(
        GetPendingClaimsQuery request,
        CancellationToken cancellationToken)
    {
        var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

        var query = _claimRepository.EntityQuery
            .Where(c =>
                c.Status == ClaimStatus.Submitted ||
                c.Status == ClaimStatus.UnderReview)
            .OrderBy(c => c.SubmittedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var claims = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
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

        return Result<PagedResult<ClaimSummaryDto>>.Success(
            new PagedResult<ClaimSummaryDto>(
                response,
                page.PageNumber,
                page.PageSize,
                totalCount));
    }
}
