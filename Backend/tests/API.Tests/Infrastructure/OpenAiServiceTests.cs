using System.Net;
using System.Text;
using Application.Common.Ai;
using FluentAssertions;
using Infrastructure.Services.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace API.Tests.Infrastructure;

/// <summary>
/// The AI client is the boundary between the application and the provider.
/// These tests pin the failure mapping and the request shape without touching
/// the network.
/// </summary>
public class OpenAiServiceTests
{
    private static AiSettings EnabledSettings() => new()
    {
        Enabled = true,
        ApiKey = "test-key",
        BaseUrl = "https://api.test/v1",
        Model = "gpt-test",
        TimeoutSeconds = 5,
        MaxOutputTokens = 123,
        Temperature = 0.1
    };

    private static OpenAiService Create(HttpMessageHandler handler, AiSettings? settings = null)
        => new(
            new HttpClient(handler),
            Options.Create(settings ?? EnabledSettings()),
            NullLogger<OpenAiService>.Instance);

    [Fact]
    public async Task CompleteAsync_Should_Fail_When_Not_Configured()
    {
        var handler = new StubHandler(_ => throw new InvalidOperationException("network must not be called"));
        var service = Create(handler, new AiSettings { Enabled = false });

        var result = await service.CompleteAsync(new AiChatRequest("system", "user"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.NotConfigured);
    }

    [Fact]
    public async Task CompleteAsync_Should_Parse_Content_And_Usage()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK,
            """
            {
              "model": "gpt-test",
              "choices": [{ "message": { "role": "assistant", "content": "hello" } }],
              "usage": { "prompt_tokens": 10, "completion_tokens": 5 }
            }
            """));

        var service = Create(handler);

        var result = await service.CompleteAsync(new AiChatRequest("system", "user"));

        result.IsSuccess.Should().BeTrue();
        result.Value.Content.Should().Be("hello");
        result.Value.Model.Should().Be("gpt-test");
        result.Value.PromptTokens.Should().Be(10);
        result.Value.CompletionTokens.Should().Be(5);
        handler.LastRequestUri!.AbsoluteUri.Should().Be("https://api.test/v1/chat/completions");
        handler.LastAuthorization.Should().Be("Bearer test-key");
        handler.LastBody.Should().Contain("\"model\":\"gpt-test\"");
        handler.LastBody.Should().Contain("\"max_tokens\":123");
    }

    [Fact]
    public async Task CompleteAsync_Should_Include_Json_Mode_And_Image_Parts()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK,
            """{ "choices": [{ "message": { "content": "{}" } }] }"""));

        var service = Create(handler);

        await service.CompleteAsync(new AiChatRequest(
            "system",
            "read this",
            JsonMode: true,
            ImageDataUrl: "data:image/png;base64,AAAA"));

        handler.LastBody.Should().Contain("\"response_format\"");
        handler.LastBody.Should().Contain("\"type\":\"json_object\"");
        handler.LastBody.Should().Contain("\"type\":\"image_url\"");
        handler.LastBody.Should().Contain("data:image/png;base64,AAAA");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "Ai.AuthenticationFailed")]
    [InlineData(HttpStatusCode.TooManyRequests, "Ai.RateLimited")]
    [InlineData(HttpStatusCode.InternalServerError, "Ai.UpstreamFailure")]
    public async Task CompleteAsync_Should_Map_Http_Failures(HttpStatusCode status, string expectedCode)
    {
        var handler = new StubHandler(_ => Json(status, """{ "error": "nope" }"""));
        var service = Create(handler);

        var result = await service.CompleteAsync(new AiChatRequest("system", "user"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public async Task CompleteAsync_Should_Reject_Unreadable_Provider_Response()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, "not-json"));
        var service = Create(handler);

        var result = await service.CompleteAsync(new AiChatRequest("system", "user"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.InvalidResponse);
    }

    [Fact]
    public async Task CompleteAsync_Should_Map_Client_Timeout()
    {
        var handler = new StubHandler(_ => throw new TaskCanceledException("timeout"));
        var service = Create(handler);

        var result = await service.CompleteAsync(new AiChatRequest("system", "user"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AiErrors.Timeout);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            => _responder = responder;

        public Uri? LastRequestUri { get; private set; }

        public string? LastBody { get; private set; }

        public string? LastAuthorization { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            LastAuthorization = request.Headers.Authorization?.ToString();
            LastBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return _responder(request);
        }
    }
}
