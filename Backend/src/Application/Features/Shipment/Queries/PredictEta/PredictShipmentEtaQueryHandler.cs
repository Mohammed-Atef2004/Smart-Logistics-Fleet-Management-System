using System.Text.Json;
using Application.Common.Ai;
using Domain.SharedKernel;
using Domain.Shipments;
using Domain.Shipments.Errors;
using Domain.Shipments.ValueObjects;

namespace Application.Features.Shipment.Queries.PredictEta;

public sealed class PredictShipmentEtaQueryHandler
    : IRequestHandler<PredictShipmentEtaQuery, Result<ShipmentEtaPredictionDto>>
{
    private readonly IShipmentRepository _shipmentRepository;
    private readonly IAiService _aiService;

    public PredictShipmentEtaQueryHandler(
        IShipmentRepository shipmentRepository,
        IAiService aiService)
    {
        _shipmentRepository = shipmentRepository;
        _aiService = aiService;
    }

    public async Task<Result<ShipmentEtaPredictionDto>> Handle(
        PredictShipmentEtaQuery request,
        CancellationToken cancellationToken)
    {
        var shipmentId = new ShipmentId(request.ShipmentId);
        var shipment = await _shipmentRepository.GetByIdAsync(shipmentId, cancellationToken);

        if (shipment is null)
            return Result<ShipmentEtaPredictionDto>.Failure(
                ShipmentErrors.NotFound(request.ShipmentId));

        var now = DateTime.UtcNow;
        var estimate = EtaEstimator.Estimate(new EtaEstimateInput(
            now,
            shipment.CreatedAt,
            shipment.Tracking.EstimatedDeliveryDate,
            shipment.DeliveredAt,
            shipment.Status,
            !string.IsNullOrWhiteSpace(shipment.Tracking.CarrierName),
            shipment.Route.Count,
            shipment.Packages.Count,
            shipment.Priority));

        var enrichment = await AiNarrative.EnrichAsync(
            _aiService,
            "Summarise the delivery ETA and delay risk and recommend an action for the operations team.",
            JsonSerializer.Serialize(new
            {
                shipmentId = shipment.Id.Value,
                trackingNumber = shipment.Tracking.TrackingNumber,
                status = shipment.Status.ToString(),
                destination = shipment.DestinationAddress.City,
                carrier = shipment.Tracking.CarrierName,
                createdAt = shipment.CreatedAt,
                carrierEta = shipment.Tracking.EstimatedDeliveryDate,
                routePoints = shipment.Route.Count,
                packages = shipment.Packages.Count,
                estimate.PredictedDeliveryDateUtc,
                estimate.ConfidenceScore,
                estimate.DelayRisk,
                estimate.Reasons
            }),
            cancellationToken);

        return Result<ShipmentEtaPredictionDto>.Success(new ShipmentEtaPredictionDto(
            shipment.Id.Value,
            shipment.Tracking.TrackingNumber,
            shipment.Status.ToString(),
            shipment.DestinationAddress.City,
            shipment.Tracking.CarrierName,
            shipment.CreatedAt,
            shipment.Tracking.EstimatedDeliveryDate,
            estimate.PredictedDeliveryDateUtc,
            estimate.ConfidenceScore,
            estimate.DelayRisk,
            Recommendation(estimate.DelayRisk),
            estimate.Reasons,
            now,
            enrichment.AiUsed,
            enrichment.Summary));
    }

    private static string Recommendation(string delayRisk) => delayRisk switch
    {
        "Critical" => "Contact the carrier now and notify the customer that the delivery is at risk.",
        "High" => "Proactively check the shipment status and confirm the carrier's next update.",
        "Medium" => "Monitor the shipment daily and confirm the carrier ETA.",
        _ => "No action needed; the shipment is on track."
    };
}
