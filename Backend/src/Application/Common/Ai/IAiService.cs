using Domain.SharedKernel;

namespace Application.Common.Ai;

/// <summary>
/// The only AI dependency the Application layer knows about. Infrastructure
/// supplies the OpenAI-compatible implementation; tests supply a fake.
/// </summary>
public interface IAiService
{
    /// <summary>
    /// True when the provider is enabled and has credentials. Slices use this
    /// to skip the network call entirely and return their deterministic result.
    /// </summary>
    bool IsConfigured { get; }

    Task<Result<AiChatResponse>> CompleteAsync(
        AiChatRequest request,
        CancellationToken cancellationToken = default);
}
