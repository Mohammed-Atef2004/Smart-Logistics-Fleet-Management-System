using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;

namespace Application.Features.Claims.Commands.ProcessClaimPayment;

public record ProcessClaimPaymentCommand(Guid ClaimId) : IRequest<Result>;

public sealed class ProcessClaimPaymentCommandHandler
    : IRequestHandler<ProcessClaimPaymentCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimRepository _claimRepository;

    public ProcessClaimPaymentCommandHandler(
        IUnitOfWork unitOfWork,
        IClaimRepository claimRepository)
    {
        _unitOfWork = unitOfWork;
        _claimRepository = claimRepository;
    }

    public async Task<Result> Handle(
        ProcessClaimPaymentCommand request,
        CancellationToken cancellationToken)
    {
        var claim = await _claimRepository.GetByIdAsync(
            new ClaimId(request.ClaimId),
            cancellationToken);

        if (claim is null)
            return Result.Failure(ClaimErrors.NotFound);

        var result = claim.ProcessPayment();
        if (result.IsFailure)
            return result;

        _claimRepository.Update(claim);
        await _unitOfWork.CompleteAsync(cancellationToken);

        return Result.Success();
    }
}
