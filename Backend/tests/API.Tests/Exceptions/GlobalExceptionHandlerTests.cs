using API.Exceptions;
using API.Exceptions.Mappings;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace API.Tests.Exceptions;

/// <summary>
/// Unit tests for the central exception handler. The handler is exercised with
/// a real <see cref="DefaultHttpContext"/> and the production mappings, so the
/// assertions cover both the mapping table and the written response.
/// </summary>
public class GlobalExceptionHandlerTests
{
    private static readonly IExceptionMapping[] Mappings =
    {
        new ValidationExceptionMapping(),
        new BadRequestExceptionMapping(),
        new NotFoundExceptionMapping(),
        new ForbiddenExceptionMapping(),
        new ConflictExceptionMapping(),
        new TimeoutExceptionMapping(),
    };

    private static GlobalExceptionHandler CreateHandler() =>
        new(Mappings, NullLogger<GlobalExceptionHandler>.Instance);

    private static async Task<HttpContext> HandleAsync(Exception exception, Action<HttpContext>? configure = null)
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-123",
        };
        context.Request.Method = "POST";
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        configure?.Invoke(context);

        var handled = await CreateHandler().TryHandleAsync(context, exception, CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.Body.Position = 0;
        return context;
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Response.Body);
        var json = await reader.ReadToEndAsync();

        json.Should().NotBeNullOrWhiteSpace();
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    [Fact]
    public async Task ValidationException_returns_400_with_errors_grouped_by_property()
    {
        var exception = new ValidationException(new[]
        {
            new ValidationFailure("Password", "Password must contain at least one special character."),
            new ValidationFailure("Password", "Password must be at least 8 characters."),
            new ValidationFailure("Email", "Email is invalid."),
        });

        var context = await HandleAsync(exception);
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.ContentType.Should().StartWith("application/problem+json");

        body.GetProperty("type").GetString().Should().Be(ProblemTypes.Validation);
        body.GetProperty("title").GetString().Should().Be("Validation failed");
        body.GetProperty("status").GetInt32().Should().Be(StatusCodes.Status400BadRequest);
        body.GetProperty("traceId").GetString().Should().Be("trace-123");

        var errors = body.GetProperty("errors");
        errors.GetProperty("Password").EnumerateArray().Select(item => item.GetString())
            .Should().BeEquivalentTo(new[]
            {
                "Password must contain at least one special character.",
                "Password must be at least 8 characters.",
            });
        errors.GetProperty("Email").EnumerateArray().Select(item => item.GetString())
            .Should().ContainSingle("Email is invalid.");

        // The response must never contain exception internals.
        body.GetRawText().Should().NotContain("ValidationException");
        body.GetRawText().Should().NotContain("at FluentValidation");
    }

    [Fact]
    public async Task Validation_failures_without_a_property_name_are_grouped_under_Request()
    {
        var exception = new ValidationException(new[]
        {
            new ValidationFailure(string.Empty, "The request is malformed."),
        });

        var context = await HandleAsync(exception);
        var body = await ReadBodyAsync(context);

        body.GetProperty("errors").GetProperty("Request").EnumerateArray()
            .Select(item => item.GetString())
            .Should().ContainSingle("The request is malformed.");
    }

    [Fact]
    public async Task Unexpected_exception_returns_500_without_leaking_internal_details()
    {
        const string sensitive = "Server=prod;Password=SuperSecret!";
        var exception = new InvalidOperationException($"Connection failed: {sensitive}");

        var context = await HandleAsync(exception);
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.InternalServerError);
        body.GetProperty("detail").GetString().Should().NotContain("SuperSecret");
        body.GetProperty("detail").GetString().Should().NotContain("Connection failed");

        var raw = body.GetRawText();
        raw.Should().NotContain("InvalidOperationException");
        raw.Should().NotContain(sensitive);
        raw.Should().NotContain("at API.");
        body.TryGetProperty("stackTrace", out _).Should().BeFalse();
        body.TryGetProperty("exception", out _).Should().BeFalse();
    }

    [Fact]
    public async Task KeyNotFoundException_returns_404_without_leaking_the_key()
    {
        var context = await HandleAsync(new KeyNotFoundException("Vehicle 42 was not found."));
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.NotFound);
        body.GetProperty("detail").GetString().Should().NotContain("Vehicle 42");
    }

    [Fact]
    public async Task DbUpdateConcurrencyException_returns_409()
    {
        var context = await HandleAsync(new DbUpdateConcurrencyException("row changed"));
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.Conflict);
    }

    [Fact]
    public async Task UnauthorizedAccessException_returns_403_without_leaking_the_message()
    {
        var context = await HandleAsync(new UnauthorizedAccessException("User ID not found in claims"));
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.Forbidden);
        body.GetProperty("detail").GetString().Should().NotContain("claims");
    }

    [Theory]
    [InlineData(typeof(ArgumentException))]
    [InlineData(typeof(FormatException))]
    [InlineData(typeof(System.Text.Json.JsonException))]
    public async Task Malformed_input_exceptions_return_400(Type exceptionType)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "bad input")!;

        var context = await HandleAsync(exception);
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.BadRequest);
    }

    [Fact]
    public async Task TimeoutException_returns_504()
    {
        var context = await HandleAsync(new TimeoutException("database timed out"));
        var body = await ReadBodyAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        body.GetProperty("type").GetString().Should().Be(ProblemTypes.Timeout);
    }

    [Fact]
    public async Task BadHttpRequestException_uses_the_status_code_it_carries()
    {
        var context = await HandleAsync(new BadHttpRequestException(
            "The request body is too large.",
            StatusCodes.Status413PayloadTooLarge));

        context.Response.StatusCode.Should().Be(StatusCodes.Status413PayloadTooLarge);
    }

    [Fact]
    public async Task Existing_response_headers_are_preserved_on_the_error_response()
    {
        var context = await HandleAsync(
            new InvalidOperationException("boom"),
            ctx => ctx.Response.Headers["Access-Control-Allow-Origin"] = "http://localhost:4200");

        context.Response.Headers["Access-Control-Allow-Origin"].ToString()
            .Should().Be("http://localhost:4200");
    }

    [Fact]
    public async Task Client_aborted_request_is_acknowledged_without_writing_a_response()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        context.RequestAborted = cancellation.Token;

        var handled = await CreateHandler().TryHandleAsync(
            context,
            new OperationCanceledException(),
            cancellation.Token);

        handled.Should().BeTrue();
        context.Response.Body.Length.Should().Be(0);
    }
}
