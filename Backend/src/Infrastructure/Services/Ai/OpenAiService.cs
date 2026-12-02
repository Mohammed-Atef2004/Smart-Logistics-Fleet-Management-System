using System.Net;
using System.Text;
using System.Text.Json;
using Application.Common.Ai;
using Domain.SharedKernel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.Ai;

/// <summary>
/// OpenAI-compatible chat-completions client.
///
/// This is the only place that knows the provider wire format. Every failure is
/// translated into an <see cref="AiErrors"/> result instead of an exception, so
/// a feature can fall back to its deterministic analysis and the API can return
/// the shared Problem Details contract.
///
/// Request bodies are built as dictionaries rather than anonymous types so
/// optional fields (JSON mode, vision payload) can be omitted cleanly.
/// </summary>
public sealed class OpenAiService : IAiService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly AiSettings _settings;
    private readonly ILogger<OpenAiService> _logger;

    public OpenAiService(
        HttpClient httpClient,
        IOptions<AiSettings> settings,
        ILogger<OpenAiService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public bool IsConfigured => _settings.IsConfigured;

    public async Task<Result<AiChatResponse>> CompleteAsync(
        AiChatRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return Result<AiChatResponse>.Failure(AiErrors.NotConfigured);

        if (!TryBuildEndpoint(out var endpoint))
            return Result<AiChatResponse>.Failure(AiErrors.NotConfigured);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                BuildPayload(request),
                Encoding.UTF8,
                "application/json")
        };

        httpRequest.Headers.Add("Authorization", $"Bearer {_settings.ApiKey}");
        httpRequest.Headers.Add("Accept", "application/json");

        try
        {
            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Result<AiChatResponse>.Failure(MapHttpFailure(response.StatusCode, body));

            return ParseResponse(body);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The caller went away: propagate cancellation instead of turning it
            // into a provider timeout.
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("AI request timed out after {Timeout} seconds.", _settings.TimeoutSeconds);
            return Result<AiChatResponse>.Failure(AiErrors.Timeout);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "AI request failed before a response was received.");
            return Result<AiChatResponse>.Failure(AiErrors.UpstreamFailure);
        }
    }

    private bool TryBuildEndpoint(out Uri endpoint)
    {
        endpoint = null!;

        if (!Uri.TryCreate(_settings.BaseUrl?.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri))
            return false;

        endpoint = new Uri(baseUri, "chat/completions");
        return true;
    }

    private string BuildPayload(AiChatRequest request)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = _settings.Model,
            ["messages"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["role"] = "system",
                    ["content"] = request.SystemPrompt
                },
                new Dictionary<string, object?>
                {
                    ["role"] = "user",
                    ["content"] = BuildUserContent(request)
                }
            },
            ["temperature"] = request.Temperature ?? _settings.Temperature,
            ["max_tokens"] = request.MaxOutputTokens ?? _settings.MaxOutputTokens
        };

        if (request.JsonMode)
            payload["response_format"] = new Dictionary<string, object?> { ["type"] = "json_object" };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private static object BuildUserContent(AiChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ImageDataUrl))
            return request.UserPrompt;

        return new object[]
        {
            new Dictionary<string, object?>
            {
                ["type"] = "text",
                ["text"] = request.UserPrompt
            },
            new Dictionary<string, object?>
            {
                ["type"] = "image_url",
                ["image_url"] = new Dictionary<string, object?>
                {
                    ["url"] = request.ImageDataUrl
                }
            }
        };
    }

    private Error MapHttpFailure(HttpStatusCode statusCode, string body)
    {
        _logger.LogWarning(
            "AI provider returned {StatusCode}. Body: {Body}",
            (int)statusCode,
            AiPrompt.Clean(body, 500));

        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => AiErrors.AuthenticationFailed,
            HttpStatusCode.TooManyRequests => AiErrors.RateLimited,
            _ => AiErrors.UpstreamFailure
        };
    }

    private Result<AiChatResponse> ParseResponse(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (!root.TryGetProperty("choices", out var choices)
                || choices.ValueKind != JsonValueKind.Array
                || choices.GetArrayLength() == 0)
                return Result<AiChatResponse>.Failure(AiErrors.InvalidResponse);

            var message = choices[0].GetProperty("message");
            var content = message.GetProperty("content").GetString();

            if (string.IsNullOrWhiteSpace(content))
                return Result<AiChatResponse>.Failure(AiErrors.InvalidResponse);

            var model = root.TryGetProperty("model", out var modelElement)
                ? modelElement.GetString() ?? _settings.Model
                : _settings.Model;

            int? promptTokens = null;
            int? completionTokens = null;

            if (root.TryGetProperty("usage", out var usage))
            {
                if (usage.TryGetProperty("prompt_tokens", out var prompt)
                    && prompt.TryGetInt32(out var promptValue))
                    promptTokens = promptValue;

                if (usage.TryGetProperty("completion_tokens", out var completion)
                    && completion.TryGetInt32(out var completionValue))
                    completionTokens = completionValue;
            }

            _logger.LogInformation(
                "AI completion succeeded with model {Model} ({PromptTokens} prompt / {CompletionTokens} completion tokens).",
                model,
                promptTokens,
                completionTokens);

            return Result<AiChatResponse>.Success(
                new AiChatResponse(content, model, promptTokens, completionTokens));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "AI provider returned a body that could not be parsed.");
            return Result<AiChatResponse>.Failure(AiErrors.InvalidResponse);
        }
    }
}
