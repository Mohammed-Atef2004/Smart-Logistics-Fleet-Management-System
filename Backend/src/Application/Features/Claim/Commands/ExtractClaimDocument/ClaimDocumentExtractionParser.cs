using System.Globalization;
using Application.Common.Ai;
using Domain.SharedKernel;

namespace Application.Features.Claims.Commands.ExtractClaimDocument;

/// <summary>Model output, kept internal because it is not an API contract.</summary>
public sealed record ClaimDocumentModel(
    string? ClaimNumber,
    string? ShipmentId,
    string? CustomerId,
    string? Description,
    decimal? TotalAmount,
    string? Currency,
    string? DocumentDate,
    List<ClaimDocumentItemModel>? Items);

public sealed record ClaimDocumentItemModel(
    string? Description,
    int? Quantity,
    decimal? UnitValue);

/// <summary>
/// Validates and normalises model output before it reaches the caller. The
/// model is treated as an untrusted parser: malformed identifiers and amounts
/// become warnings instead of exceptions, and every string is cleaned and
/// length-capped.
/// </summary>
public static class ClaimDocumentExtractionParser
{
    public const int MaxItemDescriptionLength = 500;

    public static Result<ExtractedClaimDocumentDto> Parse(
        string? content,
        string fileName,
        string contentType,
        string model)
    {
        var parsed = AiJson.TryDeserialize<ClaimDocumentModel>(content);

        if (parsed.IsFailure)
            return Result<ExtractedClaimDocumentDto>.Failure(parsed.Error);

        var value = parsed.Value;
        var warnings = new List<string>();

        var claimNumber = Clean(value.ClaimNumber, 30);
        var description = Clean(value.Description, 1_000);

        Guid? shipmentId = null;
        if (!string.IsNullOrWhiteSpace(value.ShipmentId))
        {
            if (Guid.TryParse(value.ShipmentId, out var shipmentGuid))
                shipmentId = shipmentGuid;
            else
                warnings.Add("The shipment identifier could not be read.");
        }

        Guid? customerId = null;
        if (!string.IsNullOrWhiteSpace(value.CustomerId))
        {
            if (Guid.TryParse(value.CustomerId, out var customerGuid))
                customerId = customerGuid;
            else
                warnings.Add("The customer identifier could not be read.");
        }

        decimal? totalAmount = null;
        if (value.TotalAmount is { } amount)
        {
            if (amount < 0)
                warnings.Add("A negative total amount was ignored.");
            else
                totalAmount = Math.Round(amount, 2);
        }

        string? currency = null;
        if (!string.IsNullOrWhiteSpace(value.Currency))
        {
            var candidate = value.Currency.Trim().ToUpperInvariant();

            if (candidate.Length == 3 && candidate.All(char.IsLetter))
                currency = candidate;
            else
                warnings.Add("The currency code could not be read.");
        }

        DateTime? documentDate = null;
        if (!string.IsNullOrWhiteSpace(value.DocumentDate))
        {
            if (DateTime.TryParse(
                    value.DocumentDate,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var date))
                documentDate = date;
            else
                warnings.Add("The document date could not be read.");
        }

        var items = new List<ExtractedClaimItemDto>();

        foreach (var item in value.Items ?? [])
        {
            var itemDescription = Clean(item.Description, MaxItemDescriptionLength);

            if (string.IsNullOrWhiteSpace(itemDescription))
            {
                warnings.Add("An item without a description was ignored.");
                continue;
            }

            var quantity = item.Quantity ?? 0;
            if (quantity <= 0)
            {
                warnings.Add($"Item '{itemDescription}' had no valid quantity and was ignored.");
                continue;
            }

            quantity = Math.Min(quantity, 10_000);

            decimal? unitValue = item.UnitValue is { } unit && unit >= 0
                ? Math.Round(unit, 2)
                : null;

            if (item.UnitValue is < 0)
                warnings.Add($"Item '{itemDescription}' had a negative unit value; it was ignored.");

            items.Add(new ExtractedClaimItemDto(itemDescription, quantity, unitValue));
        }

        if (string.IsNullOrWhiteSpace(claimNumber)
            && shipmentId is null
            && customerId is null
            && string.IsNullOrWhiteSpace(description)
            && totalAmount is null
            && items.Count == 0)
            warnings.Add("No claim fields could be extracted from the document.");

        return Result<ExtractedClaimDocumentDto>.Success(new ExtractedClaimDocumentDto(
            fileName,
            contentType,
            claimNumber,
            shipmentId,
            customerId,
            description,
            totalAmount,
            currency,
            documentDate,
            items,
            warnings,
            model,
            AiUsed: true));
    }

    private static string? Clean(string? value, int maxLength)
    {
        var cleaned = AiPrompt.Clean(value, maxLength);
        return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
    }
}
