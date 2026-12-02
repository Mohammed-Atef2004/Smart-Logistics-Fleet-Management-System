using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;

namespace Application.Features.Claims.Commands.SubmitClaim;

public record SubmitClaimCommand(
    Guid ShipmentId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string Description,
    string? DocumentFileName,
    string? DocumentFileUrl,
    string? DocumentContentType,
    long? DocumentFileSizeBytes
) : IRequest<Result<Guid>>;

public sealed class SubmitClaimCommandHandler
    : IRequestHandler<SubmitClaimCommand, Result<Guid>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimRepository _claimRepository;

    public SubmitClaimCommandHandler(
        IUnitOfWork unitOfWork,
        IClaimRepository claimRepository)
    {
        _unitOfWork = unitOfWork;
        _claimRepository = claimRepository;
    }

    public async Task<Result<Guid>> Handle(
        SubmitClaimCommand request,
        CancellationToken cancellationToken)
    {
        // Validate external input instead of letting ClaimAmount.Of throw (500).
        var amountResult = ClaimAmount.TryCreate(request.Amount, request.Currency);
        if (amountResult.IsFailure)
            return Result<Guid>.Failure(amountResult.Error);

        ClaimDocument? document = null;

        var hasAnyDocumentField =
            request.DocumentFileName is not null ||
            request.DocumentFileUrl is not null ||
            request.DocumentContentType is not null ||
            request.DocumentFileSizeBytes is not null;

        if (hasAnyDocumentField)
        {
            // A partially supplied document is a client error, not "no document".
            if (request.DocumentFileName is null ||
                request.DocumentFileUrl is null ||
                request.DocumentContentType is null ||
                request.DocumentFileSizeBytes is null)
                return Result<Guid>.Failure(ClaimErrors.InvalidDocument);

            var documentResult = ClaimDocument.Create(
                request.DocumentFileName,
                request.DocumentFileUrl,
                request.DocumentContentType,
                request.DocumentFileSizeBytes.Value);

            if (documentResult.IsFailure)
                return Result<Guid>.Failure(documentResult.Error);

            document = documentResult.Value;
        }

        var result = InsuranceClaim.Submit(
            request.ShipmentId,
            request.CustomerId,
            amountResult.Value,
            request.Description,
            document);

        if (result.IsFailure)
            return Result<Guid>.Failure(result.Error);

        await _claimRepository.AddAsync(result.Value);
        await _unitOfWork.CompleteAsync(cancellationToken);

        return Result<Guid>.Success(result.Value.Id.Value);
    }
}
