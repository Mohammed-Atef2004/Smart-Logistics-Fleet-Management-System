using System.Text.Json;
using Application.Common.Ai;
using Domain.Claims;
using Domain.Claims.Errors;
using Domain.Claims.ValueObjects;
using Domain.SharedKernel;

namespace Application.Features.Claims.Queries.ClaimRisk;

public sealed class GetClaimRiskQueryHandler
    : IRequestHandler<GetClaimRiskQuery, Result<ClaimRiskAssessmentDto>>
{
    private readonly IClaimRepository _claimRepository;
    private readonly IAiService _aiService;

    public GetClaimRiskQueryHandler(
        IClaimRepository claimRepository,
        IAiService aiService)
    {
        _claimRepository = claimRepository;
        _aiService = aiService;
    }

    public async Task<Result<ClaimRiskAssessmentDto>> Handle(
        GetClaimRiskQuery request,
        CancellationToken cancellationToken)
    {
        var claimId = new ClaimId(request.ClaimId);
        var claim = _claimRepository.EntityQuery
            .FirstOrDefault(c => c.Id == claimId);

        if (claim is null)
            return Result<ClaimRiskAssessmentDto>.Failure(ClaimErrors.NotFound);

        var now = DateTime.UtcNow;
        var history = _claimRepository.EntityQuery
            .Where(c => c.CustomerId == claim.CustomerId)
            .ToList();

        var otherClaims = history.Where(c => c.Id.Value != claim.Id.Value).ToList();

        var claimCountLastYear = otherClaims.Count(c => c.SubmittedAt >= now.AddDays(-365));

        var comparable = otherClaims
            .Where(c => c.ClaimAmount.Currency == claim.ClaimAmount.Currency)
            .ToList();

        var averageAmount = comparable.Count == 0
            ? 0m
            : comparable.Average(c => c.ClaimAmount.Value);

        var claimsForShipment = history.Count(c => c.ShipmentId == claim.ShipmentId);

        var assessment = ClaimRiskCalculator.Assess(new ClaimRiskInput(
            claim.ClaimAmount.Value,
            averageAmount,
            claimCountLastYear,
            claimsForShipment,
            claim.SupportingDocument is not null,
            claim.Description.Length,
            claim.Items.Count));

        var enrichment = await AiNarrative.EnrichAsync(
            _aiService,
            "Review this claim risk assessment and recommend the next review step. Do not change the score.",
            JsonSerializer.Serialize(new
            {
                claimId = claim.Id.Value,
                claimNumber = claim.ClaimNumber.Value,
                amount = claim.ClaimAmount.Value,
                currency = claim.ClaimAmount.Currency,
                status = claim.Status.ToString(),
                description = claim.Description,
                itemCount = claim.Items.Count,
                hasDocument = claim.SupportingDocument is not null,
                assessment.RiskScore,
                assessment.RiskLevel,
                assessment.Reasons
            }),
            cancellationToken);

        return Result<ClaimRiskAssessmentDto>.Success(new ClaimRiskAssessmentDto(
            claim.Id.Value,
            claim.ClaimNumber.Value,
            claim.Status.ToString(),
            claim.ClaimAmount.Value,
            claim.ClaimAmount.Currency,
            assessment.RiskScore,
            assessment.RiskLevel,
            claimCountLastYear,
            Math.Round(averageAmount, 2),
            claimsForShipment,
            claim.SupportingDocument is not null,
            Recommendation(assessment.RiskLevel),
            assessment.Reasons,
            now,
            enrichment.AiUsed,
            enrichment.Summary));
    }

    private static string Recommendation(string riskLevel) => riskLevel switch
    {
        "Critical" => "Escalate to the fraud review team and request the original documents before any payment.",
        "High" => "Assign a senior reviewer and verify the supporting documents and shipment history.",
        "Medium" => "Perform a standard document and amount check before approval.",
        _ => "Proceed with the normal review process."
    };
}
