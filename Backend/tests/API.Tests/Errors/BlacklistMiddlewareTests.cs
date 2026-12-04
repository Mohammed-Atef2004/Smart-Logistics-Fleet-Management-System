using API.Errors;
using API.Exceptions;
using Application.Common.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using WebApi.Middlewares;

namespace API.Tests.Errors;

/// <summary>
/// The blacklist middleware is the only non-controller component that writes
/// an error response directly. It must use the same Problem Details contract.
/// </summary>
public class BlacklistMiddlewareTests
{
    private sealed class FakeBlacklist : ITokenBlacklistService
    {
        public Task RevokeAsync(string jti, DateTime tokenExpiry, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default)
            => Task.FromResult(jti == "revoked-jti");
    }

    private static string CreateToken(string jti) =>
        new JwtSecurityTokenHandler().WriteToken(
            new JwtSecurityToken(claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Jti, jti),
            }));

    private static DefaultHttpContext CreateContext(string jti)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = $"Bearer {CreateToken(jti)}";
        context.Request.Path = "/api/protected";
        context.TraceIdentifier = "trace-blacklist";
        context.Response.Body = new MemoryStream();
        return context;
    }

    [Fact]
    public async Task Revoked_token_returns_401_problem_details()
    {
        var context = CreateContext("revoked-jti");
        var nextCalled = false;

        var middleware = new BlacklistMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, new FakeBlacklist());

        nextCalled.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        context.Response.ContentType.Should().StartWith(ApiProblemDetails.ContentType);

        context.Response.Body.Position = 0;
        using var document = JsonDocument.Parse(
            await new StreamReader(context.Response.Body).ReadToEndAsync());
        var root = document.RootElement;

        root.GetProperty("type").GetString().Should().Be(ProblemTypes.Unauthorized);
        root.GetProperty("status").GetInt32().Should().Be(401);
        root.GetProperty("code").GetString().Should().Be("Auth.TokenRevoked");
        root.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Active_token_continues_the_pipeline()
    {
        var context = CreateContext("active-jti");
        var nextCalled = false;

        var middleware = new BlacklistMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, new FakeBlacklist());

        nextCalled.Should().BeTrue();
        context.Response.Body.Length.Should().Be(0);
    }
}
