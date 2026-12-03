namespace Application.Features.Shipment.Queries.PredictEta;

/// <summary>
/// Predicts the delivery date and delay risk for one shipment.
/// </summary>
public sealed record PredictShipmentEtaQuery(Guid ShipmentId)
    : IRequest<Result<ShipmentEtaPredictionDto>>;

public sealed record ShipmentEtaPredictionDto(
    Guid ShipmentId,
    string TrackingNumber,
    string Status,
    string DestinationCity,
    string? CarrierName,
    DateTime CreatedAt,
    DateTime? EstimatedDeliveryDate,
    DateTime? PredictedDeliveryDate,
    int ConfidenceScore,
    string DelayRisk,
    string Recommendation,
    IReadOnlyList<string> Reasons,
    DateTime GeneratedAt,
    bool AiUsed,
    string? Summary);
