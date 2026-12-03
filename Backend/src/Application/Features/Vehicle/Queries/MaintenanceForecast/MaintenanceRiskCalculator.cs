using Application.Common.Ai;

namespace Application.Features.Vehicle.Queries.MaintenanceForecast;

public sealed record MaintenanceRiskInput(
    DateTime AsOfUtc,
    DateTime? LastCompletedMaintenanceUtc,
    DateTime? NextScheduledMaintenanceUtc,
    decimal? OdometerReading,
    bool CurrentlyInMaintenance);

public sealed record MaintenanceRiskAssessment(
    int RiskScore,
    string RiskLevel,
    DateTime PredictedMaintenanceDateUtc,
    IReadOnlyList<string> Reasons);

/// <summary>
/// Deterministic maintenance model. It deliberately does not depend on EF or
/// the clock so the same inputs always produce the same score and the rules can
/// be unit-tested without a database.
/// </summary>
public static class MaintenanceRiskCalculator
{
    private const int NoMaintenancePenalty = 20;
    private const int MissingSchedulePenalty = 10;

    public static MaintenanceRiskAssessment Assess(MaintenanceRiskInput input)
    {
        var reasons = new List<string>();
        var score = 0;

        if (input.NextScheduledMaintenanceUtc is { } scheduled)
        {
            var overdueDays = (input.AsOfUtc - scheduled).TotalDays;

            if (overdueDays > 0)
            {
                score += Math.Min(50, 30 + (int)Math.Ceiling(overdueDays));
                reasons.Add($"Scheduled maintenance is {Math.Ceiling(overdueDays)} day(s) overdue.");
            }
            else if (overdueDays >= -14)
            {
                score += 20;
                reasons.Add($"Scheduled maintenance is due in {Math.Abs(Math.Ceiling(overdueDays))} day(s).");
            }
        }

        if (input.LastCompletedMaintenanceUtc is { } lastCompleted)
        {
            var daysSince = (input.AsOfUtc - lastCompleted).TotalDays;

            if (daysSince > 365)
            {
                score += 30;
                reasons.Add($"Last completed maintenance was {Math.Ceiling(daysSince)} day(s) ago.");
            }
            else if (daysSince > 180)
            {
                score += 20;
                reasons.Add($"Last completed maintenance was {Math.Ceiling(daysSince)} day(s) ago.");
            }
            else if (daysSince > 90)
            {
                score += 10;
                reasons.Add($"Last completed maintenance was {Math.Ceiling(daysSince)} day(s) ago.");
            }
        }
        else
        {
            score += NoMaintenancePenalty;
            reasons.Add("No completed maintenance is on record.");
        }

        if (input.OdometerReading is { } odometer)
        {
            if (odometer >= 250_000m)
            {
                score += 25;
                reasons.Add($"Odometer is very high ({odometer:0} km).");
            }
            else if (odometer >= 150_000m)
            {
                score += 15;
                reasons.Add($"Odometer is high ({odometer:0} km).");
            }
            else if (odometer >= 100_000m)
            {
                score += 10;
                reasons.Add($"Odometer passed 100,000 km ({odometer:0} km).");
            }
        }

        if (input.CurrentlyInMaintenance)
        {
            score += 15;
            reasons.Add("Vehicle is currently in maintenance.");
        }

        if (input.NextScheduledMaintenanceUtc is null)
        {
            score += MissingSchedulePenalty;
            reasons.Add("No upcoming maintenance is scheduled.");
        }

        score = Math.Clamp(score, 0, 100);

        var predicted = input.NextScheduledMaintenanceUtc
            ?? input.LastCompletedMaintenanceUtc?.AddDays(180)
            ?? input.AsOfUtc.AddDays(30);

        if (reasons.Count == 0)
            reasons.Add("Maintenance is up to date and the odometer is within the normal range.");

        return new MaintenanceRiskAssessment(
            score,
            AiRiskLevel.FromScore(score),
            predicted,
            reasons);
    }
}
