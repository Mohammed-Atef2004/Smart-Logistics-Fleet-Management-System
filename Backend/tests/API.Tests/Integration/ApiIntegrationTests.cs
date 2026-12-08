using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Infrastructure.Identity;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace API.Tests.Integration;

/// <summary>
/// End-to-end tests that exercise the real HTTP pipeline. They cover the
/// cross-cutting pieces the unit tests cannot: routing, the Problem Details
/// contract, JWT authentication, the outbox interceptor and pagination.
/// </summary>
public class ApiIntegrationTests
{
    [Fact]
    public async Task Liveness_probe_is_public()
    {
        await using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Protected_endpoint_rejects_a_missing_token_with_problem_details()
    {
        await using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/api/profile");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Business_endpoints_require_authentication_by_default()
    {
        await using var factory = new ApiFactory();

        // No [Authorize] on ShipmentsController: the fallback policy must
        // protect it anyway.
        var response = await factory.CreateClient().GetAsync("/api/shipments");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Readiness_probe_stays_public_and_reports_healthy()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Touch the host so the in-memory database is created, then probe.
        await factory.LoginAsync();

        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Authentication_endpoint_is_rate_limited_per_client()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // ApiFactory pins the login policy to 10 requests per 60 seconds.
        var responses = new List<HttpResponseMessage>();
        for (var attempt = 0; attempt < 11; attempt++)
        {
            responses.Add(await client.PostAsJsonAsync("/api/authentication/login", new
            {
                email = "rate-limit@slfms.test",
                password = "WrongPassword!1",
            }));
        }

        var throttled = responses[^1];
        throttled.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        throttled.Content.Headers.ContentType!.MediaType
            .Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Login_token_authorizes_the_profile_endpoint()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        var response = await login.Client.GetAsync("/api/profile");

        response.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"body={await response.Content.ReadAsStringAsync()} " +
            $"www={string.Join(",", response.Headers.WwwAuthenticate)}");

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("email").GetString().Should().Be(ApiFactory.AdminEmail);
    }

    [Fact]
    public async Task Dashboard_summary_returns_global_counters_for_an_authenticated_user()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        var response = await login.Client.GetAsync("/api/dashboard/summary");

        response.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"body={await response.Content.ReadAsStringAsync()}");

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = payload.RootElement;
        root.GetProperty("totalShipments").GetInt32().Should().Be(0);
        root.GetProperty("trackedVehicles").GetInt32().Should().Be(0);
        root.GetProperty("pendingClaims").GetInt32().Should().Be(0);
        root.GetProperty("totalPaidAmount").GetDecimal().Should().Be(0m);
    }

    [Fact]
    public async Task Refresh_token_is_persisted_as_a_digest()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var identity = await users.FindByEmailAsync(ApiFactory.AdminEmail);

        identity.Should().NotBeNull();
        identity!.RefreshToken.Should().NotBeNullOrWhiteSpace();
        identity.RefreshToken.Should().NotBe(login.RefreshToken);
        identity.RefreshToken.Should().Be(
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(login.RefreshToken))));
    }

    [Fact]
    public async Task Refresh_token_rotates_and_authorizes_the_new_access_token()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/authentication/refresh-token",
            new { refreshToken = login.RefreshToken });

        response.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"body={await response.Content.ReadAsStringAsync()}");

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var value = payload.RootElement.GetProperty("value");
        var newAccessToken = value.GetProperty("token").GetString()!;
        var newRefreshToken = value.GetProperty("refreshToken").GetString()!;

        newAccessToken.Should().NotBeNullOrWhiteSpace();
        newRefreshToken.Should().NotBe(login.RefreshToken);

        // The freshly issued access token must be accepted by the pipeline.
        var authorized = factory.CreateClient();
        authorized.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", newAccessToken);

        var profile = await authorized.GetAsync("/api/profile");
        profile.StatusCode.Should().Be(HttpStatusCode.OK);

        // The presented token was rotated and can never be replayed.
        var replayed = await factory.CreateClient().PostAsJsonAsync(
            "/api/authentication/refresh-token",
            new { refreshToken = login.RefreshToken });

        replayed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        replayed.Content.Headers.ContentType!.MediaType
            .Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Shipment_list_returns_one_page_plus_metadata()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();
        var client = login.Client;

        for (var index = 0; index < 5; index++)
            await CreateShipmentAsync(client, $"TRK-PAGE-{index:000}");

        var response = await client.GetAsync("/api/shipments?pageNumber=2&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = payload.RootElement;

        root.GetProperty("items").GetArrayLength().Should().Be(2);
        root.GetProperty("pageNumber").GetInt32().Should().Be(2);
        root.GetProperty("pageSize").GetInt32().Should().Be(2);
        root.GetProperty("totalCount").GetInt32().Should().Be(5);
        root.GetProperty("totalPages").GetInt32().Should().Be(3);
        root.GetProperty("hasPreviousPage").GetBoolean().Should().BeTrue();
        root.GetProperty("hasNextPage").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Page_size_is_clamped_to_the_server_maximum()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        var response = await login.Client
            .GetAsync("/api/shipments?pageNumber=1&pageSize=1000");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        payload.RootElement.GetProperty("pageSize").GetInt32().Should().Be(100);
    }

    [Fact]
    public async Task Creating_a_shipment_persists_its_domain_event_in_the_outbox()
    {
        await using var factory = new ApiFactory();
        var login = await factory.LoginAsync();

        await CreateShipmentAsync(login.Client, "TRK-OUTBOX-1");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var messages = await db.OutboxMessages.ToListAsync();
        messages.Should().NotBeEmpty();
        messages.Should().OnlyContain(message => message.ProcessedOnUtc == null);
        messages.Should().Contain(message => message.Type.Contains("Shipment"));
    }

    private static async Task<Guid> CreateShipmentAsync(HttpClient client, string trackingNumber)
    {
        var response = await client.PostAsJsonAsync("/api/shipments", new
        {
            senderId = "sender-1",
            street = "1 Test Street",
            city = "Cairo",
            state = "Cairo",
            zipCode = "11511",
            country = "Egypt",
            apartmentUnit = (string?)null,
            trackingNumber,
            priority = 0,
            recipientName = "Recipient",
            recipientPhone = "+201000000000",
            specialInstructions = (string?)null,
        });

        response.StatusCode.Should().Be(
            HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());

        return await response.Content.ReadFromJsonAsync<Guid>();
    }
}
