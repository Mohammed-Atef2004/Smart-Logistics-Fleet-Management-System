namespace Application.Common.Ai;

/// <summary>
/// Configuration for the AI provider. The section is bound once by
/// <c>AddApplication</c> and consumed by both the Application slices (to decide
/// whether to enrich a deterministic result) and the Infrastructure client.
///
/// The API key is never stored in source control: set it with
/// <c>dotnet user-secrets set "Ai:ApiKey" "..."</c> (or the
/// <c>Ai__ApiKey</c> environment variable in production).
/// </summary>
public sealed class AiSettings
{
    public const string SectionName = "Ai";

    /// <summary>Master switch. When false every AI call fails fast with <c>Ai.NotConfigured</c>.</summary>
    public bool Enabled { get; init; }

    /// <summary>Provider secret. Missing or blank means AI is not configured.</summary>
    public string? ApiKey { get; init; }

    /// <summary>OpenAI-compatible base URL, for example <c>https://api.openai.com/v1</c>.</summary>
    public string BaseUrl { get; init; } = "https://api.openai.com/v1";

    /// <summary>Chat model used for every feature unless a request overrides it.</summary>
    public string Model { get; init; } = "gpt-4o-mini";

    /// <summary>Hard client timeout. Clamped to a safe range when the client is built.</summary>
    public int TimeoutSeconds { get; init; } = 30;

    /// <summary>Default completion budget per call.</summary>
    public int MaxOutputTokens { get; init; } = 800;

    /// <summary>Default sampling temperature. Low by default: these are analytical answers.</summary>
    public double Temperature { get; init; } = 0.2;

    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(ApiKey);
}
