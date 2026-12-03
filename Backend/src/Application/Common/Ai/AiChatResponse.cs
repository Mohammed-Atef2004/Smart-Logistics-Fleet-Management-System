namespace Application.Common.Ai;

/// <summary>Normalised provider response, including token usage for cost logging.</summary>
public sealed record AiChatResponse(
    string Content,
    string Model,
    int? PromptTokens = null,
    int? CompletionTokens = null);
