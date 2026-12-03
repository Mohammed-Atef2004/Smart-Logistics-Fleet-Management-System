using Application.Common.Ai;
using Domain.Shipments.Enums;

namespace Application.Features.Shipment.Queries.PredictEta;

public sealed record EtaEstimateInput(
    DateTime AsOfUtc,
    DateTime CreatedAtUtc,
    DateTime? EstimatedDeliveryDateUtc,
    DateTime? DeliveredAtUtc,
    ShipmentStatus Status,
    bool HasCarrier,
    int RoutePointCount,
    int PackageCount,
    ShipmentPriority Priority);

public sealed record EtaEstimate(
    DateTime? PredictedDeliveryDateUtc,
    int ConfidenceScore,
    string DelayRisk,
    IReadOnlyList<string> Reasons);

/// <summary>
/// Deterministic ETA fallback. When a carrier supplied an estimated date it is
/// used as the base; otherwise the promise date is derived from the priority
/// and the creation date. Confidence reflects how much of the shipment data is
/// actually present.
/// </summary>
public static class EtaEstimator
{
    public static EtaEstimate Estimate(EtaEstimateInput input)
    {
        if (input.Status == ShipmentStatus.Delivered)
        {
            return new EtaEstimate(
                input.DeliveredAtUtc ?? input.EstimatedDeliveryDateUtc ?? input.CreatedAtUtc,
                100,
                "Low",
                ["Shipment has already been delivered."]);
        }

        if (input.Status is ShipmentStatus.Cancelled or ShipmentStatus.Returned or ShipmentStatus.Failed)
        {
            return new EtaEstimate(
                null,
                0,
                "High",
                [$"Shipment is in a terminal state ({input.Status}); no delivery ETA applies."]);
        }

        var predicted = input.EstimatedDeliveryDateUtc
            ?? input.CreatedAtUtc.AddDays(BaseTransitDays(input.Priority));

        var reasons = new List<string>();
        var riskScore = 0;
        var confidence = 55;

        if (input.HasCarrier)
        {
            confidence += 15;
            reasons.Add("A carrier is assigned.");
        }
        else
        {
            riskScore += 15;
            reasons.Add("No carrier has been assigned.");
        }

        if (input.EstimatedDeliveryDateUtc is not null)
        {
            confidence += 10;
            reasons.Add("The carrier provided an estimated delivery date.");
        }
        else
        {
            riskScore += 10;
            reasons.Add("No carrier ETA was supplied; the date is derived from priority and creation time.");
        }

        if (input.RoutePointCount > 0)
        {
            confidence += 10;
            reasons.Add($"Shipment has {input.RoutePointCount} recorded route point(s).");
        }
        else
        {
            riskScore += 10;
            reasons.Add("No route points have been recorded yet.");
        }

        if (input.PackageCount > 0)
            confidence += 5;

        if (input.Status is ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery)
            confidence += 5;

        if (input.Status == ShipmentStatus.AtCustoms)
        {
            riskScore += 10;
            reasons.Add("Shipment is currently at customs.");
        }

        if (predicted < input.AsOfUtc)
        {
            riskScore += 50;
            confidence -= 20;
            reasons.Add("The current delivery date is already in the past.");
        }

        confidence = Math.Clamp(confidence, 0, 100);
        riskScore = Math.Clamp(riskScore, 0, 100);

        if (reasons.Count == 0)
            reasons.Add("Shipment has a complete data set and no delay signals.");

        return new EtaEstimate(
            predicted,
            confidence,
            AiRiskLevel.FromScore(riskScore),
            reasons);
    }

    private static int BaseTransitDays(ShipmentPriority priority) => priority switch
    {
        ShipmentPriority.Overnight => 1,
        ShipmentPriority.Express => 2,
        ShipmentPriority.Standard => 4,
        _ => 7
    };
}
