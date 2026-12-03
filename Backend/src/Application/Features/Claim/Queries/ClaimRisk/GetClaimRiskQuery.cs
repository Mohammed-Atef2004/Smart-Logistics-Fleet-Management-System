namespace Application.Features.Claims.Queries.ClaimRisk;

/// <summary>
/// Produces an explainable risk score for a pending claim. The deterministic
/// score is always returned; the AI layer may add a narrative on top.
/// </summary>
public sealed record GetClaimRiskQuery(Guid ClaimId)
    : IRequest<Result<ClaimRiskAssessmentDto>>;

public sealed record ClaimRiskAssessmentDto(
    Guid ClaimId,
    string ClaimNumber,
    string Status,
    decimal ClaimAmount,
    string Currency,
    int RiskScore,
    string RiskLevel,
    int CustomerClaimCountLastYear,
    decimal CustomerAverageAmount,
    int ClaimsForSameShipment,
    bool HasSupportingDocument,
    string Recommendation,
    IReadOnlyList<string> Reasons,
    DateTime AssessedAt,
    bool AiUsed,
    string? Summary);
