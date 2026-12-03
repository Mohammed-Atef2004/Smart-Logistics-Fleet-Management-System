using API.Errors;
using API.Exceptions;
using Domain.SharedKernel;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace API.Tests.Errors;

/// <summary>
/// Runs the real MVC pipeline over an in-memory TestServer. It proves that
/// model-binding failures and controller result failures share one contract,
/// not just that the factory can be called in isolation.
/// </summary>
public sealed class ErrorContractPipelineTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        builder.Services
            .AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = ModelValidationProblem.Create;
            })
            .AddApplicationPart(typeof(TestErrorsController).Assembly);

        builder.Services.AddGlobalExceptionHandling();

        _app = builder.Build();
        _app.UseExceptionHandler();
        _app.UseStatusCodePages(ApiProblemDetails.WriteStatusCodeProblemAsync);
        _app.MapGet("/empty-unauthorized", (HttpContext context) =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        });
        _app.MapControllers();

        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task Model_validation_failure_uses_the_unified_contract()
    {
        var response = await _client.PostAsJsonAsync("/api/test-errors/model", new { });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType
            .Should().Be(ApiProblemDetails.ContentType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        root.GetProperty("type").GetString().Should().Be(ProblemTypes.Validation);
        root.GetProperty("title").GetString().Should().Be("Validation failed");
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("errors").TryGetProperty("Email", out _).Should().BeTrue();
        root.GetProperty("errors").TryGetProperty("Password", out _).Should().BeTrue();
        root.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("not-found", 404, "Vehicle.NotFound")]
    [InlineData("conflict", 409, "Shift.Overlap")]
    [InlineData("unauthorized", 401, "User.InvalidCredentials")]
    public async Task Controller_errors_use_the_unified_contract(
        string route,
        int expectedStatus,
        string expectedCode)
    {
        var response = await _client.GetAsync($"/api/test-errors/{route}");

        response.StatusCode.Should().Be((HttpStatusCode)expectedStatus);
        response.Content.Headers.ContentType!.MediaType
            .Should().Be(ApiProblemDetails.ContentType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        root.GetProperty("status").GetInt32().Should().Be(expectedStatus);
        root.GetProperty("code").GetString().Should().Be(expectedCode);
        root.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        root.GetProperty("instance").GetString().Should().Be($"/api/test-errors/{route}");
    }

    [Fact]
    public async Task Result_validation_errors_are_grouped_in_the_response()
    {
        var response = await _client.GetAsync("/api/test-errors/validation-result");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("errors");

        errors.GetProperty("Email").EnumerateArray()
            .Select(item => item.GetString())
            .Should().ContainSingle("Email is invalid.");
        errors.GetProperty("Password").EnumerateArray()
            .Select(item => item.GetString())
            .Should().ContainSingle("Password is required.");
    }

    [Fact]
    public async Task Routing_404_is_filled_with_the_unified_contract()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType
            .Should().Be(ApiProblemDetails.ContentType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        root.GetProperty("type").GetString().Should().Be(ProblemTypes.NotFound);
        root.GetProperty("status").GetInt32().Should().Be(404);
        root.GetProperty("code").GetString().Should().Be("Http.NotFound");
        root.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Empty_401_is_filled_with_the_unified_contract()
    {
        var response = await _client.GetAsync("/empty-unauthorized");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType
            .Should().Be(ApiProblemDetails.ContentType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        root.GetProperty("type").GetString().Should().Be(ProblemTypes.Unauthorized);
        root.GetProperty("status").GetInt32().Should().Be(401);
        root.GetProperty("code").GetString().Should().Be("Auth.Unauthorized");
    }
}

/// <summary>Test-only controller that exercises the shared error factory.</summary>
[ApiController]
[Route("api/test-errors")]
public sealed class TestErrorsController : ControllerBase
{
    [HttpPost("model")]
    public IActionResult Model([FromBody] ModelRequest request) => Ok(request);

    [HttpGet("not-found")]
    public IActionResult NotFoundError() =>
        this.ToProblemResult(new Error("Vehicle.NotFound", "Vehicle was not found."));

    [HttpGet("conflict")]
    public IActionResult ConflictError() =>
        this.ToProblemResult(new Error("Shift.Overlap", "The driver already has a shift in this time window."));

    [HttpGet("unauthorized")]
    public IActionResult UnauthorizedError() =>
        this.ToProblemResult(new Error("User.InvalidCredentials", "Invalid email or password."));

    [HttpGet("validation-result")]
    public IActionResult ValidationResultError() =>
        this.ToProblemResult(ValidationResult.WithErrors(new[]
        {
            new Error("Email", "Email is invalid."),
            new Error("Password", "Password is required."),
        }));

    public sealed record ModelRequest(string Email, string Password);
}
