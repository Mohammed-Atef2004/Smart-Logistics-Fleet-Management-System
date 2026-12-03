using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;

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
        // Validate before constructing the value object, which throws on bad input.
        var approvedResult = ClaimAmount.TryCreate(request.ApprovedAmount, request.Currency);
        if (approvedResult.IsFailure)
            return Result.Failure(approvedResult.Error);

        var claim = await _claimRepository.GetByIdAsync(
            new ClaimId(request.ClaimId),
            cancellationToken);

        if (claim is null)
            return Result.Failure(ClaimErrors.NotFound);

        var result = claim.Approve(approvedResult.Value);
        if (result.IsFailure)
            return result;

        _claimRepository.Update(claim);
        await _unitOfWork.CompleteAsync(cancellationToken);

        return Result.Success();
    }
}
