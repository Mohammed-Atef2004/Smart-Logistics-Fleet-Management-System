using System.Text.Json;
using Domain.SharedKernel;

namespace Application.Common.Ai;

/// <summary>
/// Strict JSON parsing for model output. Models sometimes wrap JSON in a
/// Markdown fence even when asked not to, so fences are stripped before
/// deserialization. Anything else that is not valid JSON becomes
/// <see cref="AiErrors.InvalidResponse"/> and the caller falls back to its
/// deterministic result.
/// </summary>
public static class AiJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public static Result<T> TryDeserialize<T>(string? content)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result<T>.Failure(AiErrors.InvalidResponse);

        var json = StripMarkdownFence(content.Trim());

        try
        {
            var value = JsonSerializer.Deserialize<T>(json, Options);

            return value is null
                ? Result<T>.Failure(AiErrors.InvalidResponse)
                : Result<T>.Success(value);
        }
        catch (JsonException)
        {
            return Result<T>.Failure(AiErrors.InvalidResponse);
        }
    }

    private static string StripMarkdownFence(string content)
    {
        if (!content.StartsWith("```", StringComparison.Ordinal))
            return content;

        var firstLineEnd = content.IndexOf('\n');
        if (firstLineEnd < 0)
            return content;

        var body = content[(firstLineEnd + 1)..];
        var closingFence = body.LastIndexOf("```", StringComparison.Ordinal);

        return closingFence >= 0
            ? body[..closingFence].Trim()
            : body.Trim();
    }
}
