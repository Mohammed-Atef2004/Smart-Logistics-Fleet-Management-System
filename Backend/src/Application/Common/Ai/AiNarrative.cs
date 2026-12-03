using Domain.SharedKernel;

namespace Application.Common.Ai;

/// <summary>JSON envelope every narrative feature asks the model to return.</summary>
public sealed record AiNarrativeResponse(string? Summary, string? Recommendation);

/// <summary>Result of an optional narrative enrichment call.</summary>
public readonly record struct AiNarrativeEnrichment(
    bool AiUsed,
    string? Summary,
    string? Recommendation)
{
    public static readonly AiNarrativeEnrichment None = new(false, null, null);
}

/// <summary>
/// One shared enrichment path for the analytical features: the deterministic
/// result is always returned, and the model may add a short narrative on top.
/// Any provider or parsing failure degrades to <see cref="AiNarrativeEnrichment.None"/>
/// so a network problem never turns into an API error.
/// </summary>
public static class AiNarrative
{
    private const string SystemPrompt =
        "You are a logistics operations analyst. " + AiPrompt.GroundingRule + " " +
        "Reply with a JSON object with exactly two keys: 'summary' (at most 80 words) " +
        "and 'recommendation' (at most 40 words, or null). Do not add other keys.";

    public static async Task<AiNarrativeEnrichment> EnrichAsync(
        IAiService ai,
        string instruction,
        string data,
        CancellationToken cancellationToken = default)
    {
        if (!ai.IsConfigured)
            return AiNarrativeEnrichment.None;

        var request = new AiChatRequest(
            SystemPrompt: SystemPrompt,
            UserPrompt: instruction + "\n" + AiPrompt.Fence("data", data),
            Temperature: 0.2,
            MaxOutputTokens: 400,
            JsonMode: true);

        var response = await ai.CompleteAsync(request, cancellationToken);

        if (response.IsFailure)
            return AiNarrativeEnrichment.None;

        var parsed = AiJson.TryDeserialize<AiNarrativeResponse>(response.Value.Content);

        if (parsed.IsFailure || string.IsNullOrWhiteSpace(parsed.Value.Summary))
            return AiNarrativeEnrichment.None;

        var summary = AiPrompt.Clean(parsed.Value.Summary, 1_200);
        var recommendation = AiPrompt.Clean(parsed.Value.Recommendation, 600);

        return new AiNarrativeEnrichment(
            true,
            summary,
            string.IsNullOrWhiteSpace(recommendation) ? null : recommendation);
    }
}
