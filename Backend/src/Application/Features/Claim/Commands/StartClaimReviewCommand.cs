using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Claims.Commands.StartClaimReview;

public record StartClaimReviewCommand(Guid ClaimId) : IRequest<Result>;

public sealed class StartClaimReviewCommandHandler : IRequestHandler<StartClaimReviewCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimRepository _claimRepository;

    public StartClaimReviewCommandHandler(IUnitOfWork unitOfWork, IClaimRepository claimRepository)
    {
        _unitOfWork = unitOfWork;
        _claimRepository = claimRepository;
    }

    public async Task<Result> Handle(StartClaimReviewCommand request, CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.EntityQuery
            .FirstOrDefaultAsync(x => x.Id == new ClaimId(request.ClaimId), cancellationToken);

        if (claim is null)
            return Result.Failure(ClaimErrors.NotFound);

        var result = claim.StartReview();

        if (result.IsFailure)
            return result;

        await _unitOfWork.CompleteAsync();
        return Result.Success();
    }
}
