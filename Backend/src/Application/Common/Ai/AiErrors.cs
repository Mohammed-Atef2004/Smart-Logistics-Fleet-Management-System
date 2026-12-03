using Domain.SharedKernel;

namespace Application.Common.Ai;

/// <summary>
/// AI failures are expected conditions, not exceptions. They flow through the
/// same <see cref="Result"/> pipeline as domain failures so the API can return
/// the shared Problem Details contract, and so a feature can fall back to its
/// deterministic analysis when the provider is unavailable.
/// </summary>
public static class AiErrors
{
    public static readonly Error NotConfigured =
        new("Ai.NotConfigured",
            "AI features are not configured. Set Ai:Enabled to true and provide Ai:ApiKey.");

    public static readonly Error AuthenticationFailed =
        new("Ai.AuthenticationFailed",
            "The AI provider rejected the configured credentials.");

    public static readonly Error UpstreamFailure =
        new("Ai.UpstreamFailure",
            "The AI provider could not complete the request.");

    public static readonly Error Timeout =
        new("Ai.Timeout",
            "The AI provider did not respond in time.");

    public static readonly Error RateLimited =
        new("Ai.RateLimited",
            "The AI provider rate limit was reached. Try again later.");

    public static readonly Error InvalidResponse =
        new("Ai.InvalidResponse",
            "The AI provider returned a response that could not be read.");

    public static readonly Error UnsupportedDocument =
        new("Ai.UnsupportedDocument",
            "Only plain-text and image documents can be analysed.");

    public static readonly Error DocumentTooLarge =
        new("Ai.DocumentTooLarge",
            "The document is too large to analyse. The limit is 5 MB.");

    public static readonly Error InvalidQuestion =
        new("Ai.InvalidQuestion",
            "A non-empty question is required.");
}
