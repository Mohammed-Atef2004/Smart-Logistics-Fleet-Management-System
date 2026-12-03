using Application.Common.Ai;

namespace Application.Features.Claims.Queries.ClaimRisk;

public sealed record ClaimRiskInput(
    decimal ClaimAmount,
    decimal CustomerAverageAmount,
    int CustomerClaimCountLastYear,
    int ClaimsForSameShipment,
    bool HasSupportingDocument,
    int DescriptionLength,
    int ItemCount);

public sealed record ClaimRiskAssessment(
    int RiskScore,
    string RiskLevel,
    IReadOnlyList<string> Reasons);

/// <summary>
/// Deterministic fraud/risk signals. The rules are intentionally conservative:
/// every point added to the score comes with a human-readable reason, so a
/// reviewer can see why a claim was flagged.
/// </summary>
public static class ClaimRiskCalculator
{
    public static ClaimRiskAssessment Assess(ClaimRiskInput input)
    {
        var score = 0;
        var reasons = new List<string>();

        if (input.CustomerAverageAmount > 0)
        {
            var ratio = input.ClaimAmount / input.CustomerAverageAmount;

            if (ratio >= 3m)
            {
                score += 30;
                reasons.Add($"Claim amount is {ratio:0.0}x this customer's average.");
            }
            else if (ratio >= 2m)
            {
                score += 20;
                reasons.Add($"Claim amount is {ratio:0.0}x this customer's average.");
            }
            else if (ratio >= 1.5m)
            {
                score += 10;
                reasons.Add($"Claim amount is {ratio:0.0}x this customer's average.");
            }
        }

        if (input.CustomerClaimCountLastYear >= 5)
        {
            score += 20;
            reasons.Add($"Customer filed {input.CustomerClaimCountLastYear} claims in the last year.");
        }
        else if (input.CustomerClaimCountLastYear >= 3)
        {
            score += 10;
            reasons.Add($"Customer filed {input.CustomerClaimCountLastYear} claims in the last year.");
        }

        if (input.ClaimsForSameShipment > 1)
        {
            score += 25;
            reasons.Add($"Shipment already has {input.ClaimsForSameShipment} claims.");
        }

        if (!input.HasSupportingDocument)
        {
            score += 15;
            reasons.Add("No supporting document is attached.");
        }

        if (input.DescriptionLength < 30)
        {
            score += 10;
            reasons.Add("Claim description is very short.");
        }

        if (input.ItemCount == 0)
        {
            score += 5;
            reasons.Add("Claim has no itemised breakdown.");
        }

        if (input.ClaimAmount >= 50_000m)
        {
            score += 10;
            reasons.Add("Claim amount is in the highest value band.");
        }
        else if (input.ClaimAmount >= 10_000m)
        {
            score += 5;
            reasons.Add("Claim amount is above the routine review band.");
        }

        score = Math.Clamp(score, 0, 100);

        if (reasons.Count == 0)
            reasons.Add("No elevated risk signals were found.");

        return new ClaimRiskAssessment(score, AiRiskLevel.FromScore(score), reasons);
    }
}
