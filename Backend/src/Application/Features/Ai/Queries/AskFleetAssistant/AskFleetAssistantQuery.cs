namespace Application.Features.Ai.Queries.AskFleetAssistant;

/// <summary>
/// Natural-language question answered from a read-only fleet snapshot. The
/// snapshot is always returned as metrics, so the endpoint is still useful when
/// the AI provider is disabled.
/// </summary>
public sealed record AskFleetAssistantQuery(string Question)
    : IRequest<Result<FleetAssistantAnswerDto>>;

public sealed record FleetAssistantAnswerDto(
    string Answer,
    IReadOnlyDictionary<string, int> Metrics,
    IReadOnlyList<string> DataSources,
    DateTime GeneratedAt,
    bool AiUsed);
