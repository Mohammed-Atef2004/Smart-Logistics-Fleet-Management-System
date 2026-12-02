namespace Application.Common.Ai;

/// <summary>
/// Provider-agnostic chat request. <see cref="ImageDataUrl"/> carries an
/// optional <c>data:image/...;base64,...</c> payload for vision-capable models.
/// </summary>
public sealed record AiChatRequest(
    string SystemPrompt,
    string UserPrompt,
    double? Temperature = null,
    int? MaxOutputTokens = null,
    bool JsonMode = false,
    string? ImageDataUrl = null);
