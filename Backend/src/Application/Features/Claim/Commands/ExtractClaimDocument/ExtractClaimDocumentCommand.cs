namespace Application.Features.Claims.Commands.ExtractClaimDocument;

/// <summary>
/// Extracts structured claim fields from a text or image document. The
/// document travels as base64 so the endpoint stays a normal JSON API; the
/// Application layer never touches the request pipeline.
/// </summary>
public sealed record ExtractClaimDocumentCommand(
    string FileName,
    string ContentType,
    string ContentBase64,
    Guid? ClaimId = null)
    : IRequest<Result<ExtractedClaimDocumentDto>>;

public sealed record ExtractedClaimDocumentDto(
    string FileName,
    string ContentType,
    string? ClaimNumber,
    Guid? ShipmentId,
    Guid? CustomerId,
    string? Description,
    decimal? TotalAmount,
    string? Currency,
    DateTime? DocumentDate,
    IReadOnlyList<ExtractedClaimItemDto> Items,
    IReadOnlyList<string> Warnings,
    string Model,
    bool AiUsed);

public sealed record ExtractedClaimItemDto(
    string Description,
    int Quantity,
    decimal? UnitValue);
