using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;

namespace Application.Features.Claims.Commands.RejectClaim;

public record RejectClaimCommand(
    Guid ClaimId,
    string Reason
) : IRequest<Result>;

public sealed class RejectClaimCommandHandler
    : IRequestHandler<RejectClaimCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimRepository _claimRepository;

    public RejectClaimCommandHandler(
        IUnitOfWork unitOfWork,
        IClaimRepository claimRepository)
    {
        _unitOfWork = unitOfWork;
        _claimRepository = claimRepository;
    }

    public async Task<Result> Handle(
        RejectClaimCommand request,
        CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetByIdAsync(
            new ClaimId(request.ClaimId),
            cancellationToken);

        if (claim is null)
            return Result.Failure(ClaimErrors.NotFound);

        var result = claim.Reject(request.Reason);
        if (result.IsFailure)
            return result;

        _claimRepository.Update(claim);
        await _unitOfWork.CompleteAsync(cancellationToken);

        return Result.Success();
    }
}
