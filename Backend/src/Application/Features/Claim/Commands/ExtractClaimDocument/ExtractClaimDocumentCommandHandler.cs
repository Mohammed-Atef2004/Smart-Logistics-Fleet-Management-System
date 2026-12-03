using System.Text;
using Application.Common.Ai;
using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using Domain.SharedKernel;

namespace Application.Features.Claims.Commands.ExtractClaimDocument;

public sealed class ExtractClaimDocumentCommandHandler
    : IRequestHandler<ExtractClaimDocumentCommand, Result<ExtractedClaimDocumentDto>>
{
    private const int MaxDocumentBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> TextContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "text/plain",
            "text/csv",
            "application/json"
        };

    private static readonly Dictionary<string, string> ImageContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["image/png"] = "image/png",
            ["image/jpeg"] = "image/jpeg",
            ["image/jpg"] = "image/jpeg",
            ["image/webp"] = "image/webp"
        };

    private readonly IClaimRepository _claimRepository;
    private readonly IAiService _aiService;

    public ExtractClaimDocumentCommandHandler(
        IClaimRepository claimRepository,
        IAiService aiService)
    {
        _claimRepository = claimRepository;
        _aiService = aiService;
    }

    public async Task<Result<ExtractedClaimDocumentDto>> Handle(
        ExtractClaimDocumentCommand request,
        CancellationToken cancellationToken)
    {
        if (request.ClaimId is { } claimId)
        {
            var claimExists = _claimRepository.EntityQuery
                .Any(c => c.Id == new ClaimId(claimId));

            if (!claimExists)
                return Result<ExtractedClaimDocumentDto>.Failure(ClaimErrors.NotFound);
        }

        if (string.IsNullOrWhiteSpace(request.ContentBase64))
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.UnsupportedDocument);

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(request.ContentBase64);
        }
        catch (FormatException)
        {
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.UnsupportedDocument);
        }

        if (bytes.Length == 0)
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.UnsupportedDocument);

        if (bytes.Length > MaxDocumentBytes)
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.DocumentTooLarge);

        var fileName = NormalizeFileName(request.FileName);
        var contentType = NormalizeContentType(request.ContentType);

        string userPrompt;
        string? imageDataUrl = null;

        if (TextContentTypes.Contains(contentType))
        {
            var text = Encoding.UTF8.GetString(bytes);

            if (string.IsNullOrWhiteSpace(text))
                return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.UnsupportedDocument);

            userPrompt =
                "Extract the claim fields from this document.\n" +
                AiPrompt.Fence("document", text);
        }
        else if (ImageContentTypes.TryGetValue(contentType, out var imageMime))
        {
            userPrompt = "Extract the claim fields from the attached document image.";
            imageDataUrl = $"data:{imageMime};base64,{Convert.ToBase64String(bytes)}";
        }
        else
        {
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.UnsupportedDocument);
        }

        if (!_aiService.IsConfigured)
            return Result<ExtractedClaimDocumentDto>.Failure(AiErrors.NotConfigured);

        var response = await _aiService.CompleteAsync(
            new AiChatRequest(
                SystemPrompt:
                    "You extract insurance claim data from documents. " + AiPrompt.GroundingRule + " " +
                    "Reply with a JSON object with keys: claimNumber, shipmentId, customerId, description, " +
                    "totalAmount, currency, documentDate (ISO 8601), and items (array of objects with " +
                    "description, quantity and unitValue). Use null when a field is not present.",
                UserPrompt: userPrompt,
                Temperature: 0,
                MaxOutputTokens: 1_200,
                JsonMode: true,
                ImageDataUrl: imageDataUrl),
            cancellationToken);

        if (response.IsFailure)
            return Result<ExtractedClaimDocumentDto>.Failure(response.Error);

        return ClaimDocumentExtractionParser.Parse(
            response.Value.Content,
            fileName,
            contentType,
            response.Value.Model);
    }

    private static string NormalizeFileName(string? fileName)
    {
        var cleaned = AiPrompt.Clean(fileName, 255);
        return string.IsNullOrWhiteSpace(cleaned) ? "document" : cleaned;
    }

    private static string NormalizeContentType(string? contentType)
        => (contentType ?? string.Empty)
            .Split(';', 2)[0]
            .Trim()
            .ToLowerInvariant();
}
