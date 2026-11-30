using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Claims.Commands.ApproveClaim;

public record ApproveClaimCommand(
    Guid ClaimId,
    decimal ApprovedAmount,
    string Currency
) : IRequest<Result>;

public sealed class ApproveClaimCommandHandler : IRequestHandler<ApproveClaimCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimRepository _claimRepository;

    public ApproveClaimCommandHandler(
        IUnitOfWork unitOfWork,
        IClaimRepository claimRepository)
    {
        _unitOfWork = unitOfWork;
        _claimRepository = claimRepository;
    }

    public async Task<Result> Handle(
        ApproveClaimCommand request,
        CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.EntityQuery
            .FirstOrDefaultAsync(
                x => x.Id == new ClaimId(request.ClaimId),
                cancellationToken);

        if (claim is null)
            return Result.Failure(ClaimErrors.NotFound);

        var approvedAmount = ClaimAmount.Of(
            request.ApprovedAmount,
            request.Currency);

        var result = claim.Approve(approvedAmount);

        if (result.IsFailure)
            return result;

        await _unitOfWork.CompleteAsync();

        return Result.Success();
    }
}
