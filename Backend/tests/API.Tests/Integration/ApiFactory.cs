using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Users;
using Domain.Users.ValueObjects;
using Infrastructure.Identity;
using Infrastructure.Persistence.Data;
using Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace API.Tests.Integration;

/// <summary>
/// Boots the real API pipeline (routing, controllers, Identity, JWT auth,
/// blacklist middleware, exception handling) against the EF Core in-memory
/// provider, so the tests need no SQL Server. Each instance owns a private
/// database name, which keeps tests independent of each other.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<API.Program>
{
    public const string AdminEmail = "admin@slfms.test";
    public const string AdminPassword = "Passw0rd!";

    // Program reads Jwt:SecretKey eagerly (fail-fast) before WebApplicationFactory
    // applies ConfigureAppConfiguration. An environment variable is visible to
    // both that early read and the later IOptions binding, so signing and
    // validation always agree on the key.
    private const string TestJwtSecret = "integration-tests-signing-key-0123456789abcdef";

    static ApiFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__SecretKey", TestJwtSecret);
    }

    private readonly string _databaseName = $"slfms-{Guid.NewGuid():N}";
    private readonly SemaphoreSlim _seedGate = new(1, 1);
    private bool _seeded;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = TestJwtSecret,
                ["Jwt:Issuer"] = "SLFMS-API",
                ["Jwt:Audience"] = "SLFMS-Client",
                ["Outbox:Enabled"] = "false",
                ["Database:AutoMigrate"] = "false",
                // Tests must not depend on the developer's local user-secrets;
                // enabling the seeder here would create an extra admin and
                // enqueue its outbox messages in the in-memory store.
                ["Seed:Enabled"] = "false",
                ["Seed:DemoData:Enabled"] = "false",
                ["Redis:ConnectionString"] = "",
                ["Observability:OtlpEndpoint"] = "",
                ["Logging:UseJsonConsole"] = "false",
                // Pin the auth limit so the rate-limit test does not depend on
                // production defaults.
                ["RateLimiting:Auth:PermitLimit"] = "10",
                ["RateLimiting:Auth:WindowSeconds"] = "60",
            }));

        builder.ConfigureTestServices(services =>
        {
            // Replace the SQL Server registration installed by Program.cs.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            {
                options.UseInMemoryDatabase(_databaseName);
                // The real registration attaches the outbox interceptor; the
                // replacement must too, or domain events would be dropped.
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<DomainEventInterceptor>());
            });
        });
    }

    public async Task<LoginResult> LoginAsync()
    {
        await SeedAdminAsync();

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/authentication/login", new
        {
            email = AdminEmail,
            password = AdminPassword,
        });

        response.EnsureSuccessStatusCode();

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var value = payload.RootElement.GetProperty("value");
        var accessToken = value.GetProperty("token").GetString()!;
        var refreshToken = value.GetProperty("refreshToken").GetString()!;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        return new LoginResult(client, accessToken, refreshToken);
    }

    private async Task SeedAdminAsync()
    {
        await _seedGate.WaitAsync();
        try
        {
            if (_seeded)
                return;

            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();

            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync("Admin"))
                await roles.CreateAsync(new IdentityRole("Admin"));

            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var identity = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
            };

            var created = await users.CreateAsync(identity, AdminPassword);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(" | ", created.Errors.Select(e => e.Description)));
            }

            await users.AddToRoleAsync(identity, "Admin");

            var email = Email.Create(AdminEmail).Value;
            var username = Username.Create("admin").Value;

            var user = User.Create(
                identity.Id,
                email,
                username,
                "Integration",
                "Admin",
                isEmailTaken: false,
                isUsernameTaken: false,
                role: UserRole.Admin).Value;

            user.ConfirmEmail();

            identity.DomainUserId = user.Id;
            await users.UpdateAsync(identity);

            db.DomainUsers.Add(user);
            await db.SaveChangesAsync();

            _seeded = true;
        }
        finally
        {
            _seedGate.Release();
        }
    }
}

public sealed record LoginResult(HttpClient Client, string AccessToken, string RefreshToken);
