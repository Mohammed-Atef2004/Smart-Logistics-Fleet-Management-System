using API.Exceptions;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace API.Tests.Exceptions;

/// <summary>
/// Integration tests that run the real <c>UseExceptionHandler</c> middleware
/// over an in-memory TestServer. They prove the handler is wired into the
/// pipeline, not just callable in isolation.
/// </summary>
public sealed class ExceptionHandlingPipelineTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddGlobalExceptionHandling();

        _app = builder.Build();

        // Same order as Program.cs: the exception handler is the outermost
        // middleware. No DeveloperExceptionPage is registered.
        _app.UseExceptionHandler();

        _app.MapGet("/validation", (RequestDelegate)ThrowValidation);
        _app.MapGet("/unexpected", (RequestDelegate)ThrowUnexpected);
        _app.MapGet("/not-found", (RequestDelegate)ThrowNotFound);

        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private static Task ThrowValidation(HttpContext _) =>
        Task.FromException(new ValidationException(new[]
        {
            new ValidationFailure("Password", "Password must contain at least one special character."),
            new ValidationFailure("Password", "Password must be at least 8 characters."),
            new ValidationFailure("Email", "Email is invalid."),
        }));

    private static Task ThrowUnexpected(HttpContext _) =>
        Task.FromException(new InvalidOperationException(
            "Secret connection string: Server=prod;Password=SuperSecret!"));

    private static Task ThrowNotFound(HttpContext _) =>
        Task.FromException(new KeyNotFoundException("Shipment 42 was not found."));

    [Fact]
    public async Task ValidationException_becomes_a_400_problem_details_response()
    {
        var response = await _client.GetAsync("/validation");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("type").GetString().Should().Be(ProblemTypes.Validation);
        root.GetProperty("errors").GetProperty("Password").EnumerateArray()
            .Select(item => item.GetString())
            .Should().Contain(new[]
            {
                "Password must contain at least one special character.",
                "Password must be at least 8 characters.",
            });
        root.GetProperty("errors").GetProperty("Email").EnumerateArray()
            .Select(item => item.GetString())
            .Should().ContainSingle("Email is invalid.");
        root.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Unexpected_exception_becomes_a_500_without_internal_details()
    {
        var response = await _client.GetAsync("/unexpected");
        var raw = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        raw.Should().NotContain("SuperSecret");
        raw.Should().NotContain("InvalidOperationException");
        raw.Should().NotContain("at API.");
        raw.Should().NotContain("stackTrace");
    }

    [Fact]
    public async Task KeyNotFoundException_becomes_a_404_problem_details_response()
    {
        var response = await _client.GetAsync("/not-found");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("type").GetString().Should().Be(ProblemTypes.NotFound);
        document.RootElement.GetProperty("detail").GetString().Should().NotContain("Shipment 42");
    }
}
