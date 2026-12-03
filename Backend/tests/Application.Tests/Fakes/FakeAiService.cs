using Application.Common.Ai;
using Domain.SharedKernel;

namespace Application.Tests.Fakes;

/// <summary>
/// Deterministic AI double. Tests either leave it unconfigured (the production
/// default) or install a responder to simulate a provider answer.
/// </summary>
public sealed class FakeAiService : IAiService
{
    public bool IsConfigured { get; set; }

    public List<AiChatRequest> Requests { get; } = [];

    public Func<AiChatRequest, Result<AiChatResponse>>? Responder { get; set; }

    public Task<Result<AiChatResponse>> CompleteAsync(
        AiChatRequest request,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(request);

        return Task.FromResult(
            Responder?.Invoke(request)
            ?? Result<AiChatResponse>.Failure(AiErrors.NotConfigured));
    }

    public void RespondWith(string content, string model = "test-model")
        => Responder = _ => Result<AiChatResponse>.Success(
            new AiChatResponse(content, model, 10, 10));
}
