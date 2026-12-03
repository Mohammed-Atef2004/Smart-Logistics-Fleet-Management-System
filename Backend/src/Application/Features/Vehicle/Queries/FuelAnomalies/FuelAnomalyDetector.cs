using Domain.Vehicles;

namespace Application.Features.Vehicle.Queries.FuelAnomalies;

public sealed record FuelAnomalyDetection(
    VehicleFuelReading Latest,
    decimal BaselineLitersPer100Km,
    decimal DeviationPercent,
    decimal StandardDeviations,
    string Severity,
    IReadOnlyList<string> Reasons);

/// <summary>
/// Compares a vehicle's latest consumption with its own prior readings instead
/// of a fleet-wide average, so a naturally thirsty model is not flagged.
/// At least three prior consumption readings are required before a baseline is
/// trusted.
/// </summary>
public static class FuelAnomalyDetector
{
    private const int MinimumBaselineReadings = 3;

    public static FuelAnomalyDetection? Detect(IReadOnlyList<VehicleFuelReading> readings)
    {
        var usable = readings
            .Where(r => r.LitersPer100Km is not null)
            .OrderBy(r => r.RecordedAt)
            .ToList();

        if (usable.Count < MinimumBaselineReadings + 1)
            return null;

        var latest = usable[^1];
        var baseline = usable.Take(usable.Count - 1).ToList();
        var mean = baseline.Average(r => (double)r.LitersPer100Km!.Value);

        if (mean <= 0)
            return null;

        var variance = baseline.Average(r => Math.Pow((double)r.LitersPer100Km!.Value - mean, 2));
        var standardDeviation = Math.Sqrt(variance);

        var latestValue = (double)latest.LitersPer100Km!.Value;
        var deviationPercent = (latestValue - mean) / mean * 100d;
        var standardDeviations = standardDeviation > 0
            ? (latestValue - mean) / standardDeviation
            : 0d;

        var severity = standardDeviations >= 2.5 || deviationPercent >= 50
            ? "High"
            : standardDeviations >= 1.5 || deviationPercent >= 25
                ? "Medium"
                : null;

        if (severity is null)
            return null;

        var reasons = new List<string>
        {
            $"Latest consumption is {deviationPercent:0.0}% above the vehicle baseline of {mean:0.00} L/100km."
        };

        if (standardDeviation > 0)
            reasons.Add($"The reading is {standardDeviations:0.00} standard deviations above the baseline.");

        reasons.Add("Check for a fuel leak, sensor drift, harsh driving or an unusually heavy load.");

        return new FuelAnomalyDetection(
            latest,
            Math.Round((decimal)mean, 2),
            Math.Round((decimal)deviationPercent, 1),
            Math.Round((decimal)standardDeviations, 2),
            severity,
            reasons);
    }
}
