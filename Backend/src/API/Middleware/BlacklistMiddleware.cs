using API.Errors;
using Application.Common.Interfaces;
using Domain.SharedKernel;
using System.IdentityModel.Tokens.Jwt;

namespace WebApi.Middlewares;

public sealed class BlacklistMiddleware
{
    private readonly RequestDelegate _next;

    public BlacklistMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITokenBlacklistService blacklist)
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();

        if (authHeader is not null && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader["Bearer ".Length..].Trim();

            var handler = new JwtSecurityTokenHandler();

            if (handler.CanReadToken(token))
            {
                var jwtToken = handler.ReadJwtToken(token);
                var jti = jwtToken.Id;

                if (!string.IsNullOrEmpty(jti) &&
                    await blacklist.IsRevokedAsync(jti, context.RequestAborted))
                {
                    // Same Problem Details contract as every other error, so a
                    // client can parse revoked-token responses with the same
                    // code path it uses for controller and exception errors.
                    var problem = ApiProblemDetails.Create(
                        new Error(
                            "Auth.TokenRevoked",
                            "This token has been revoked. Please login again."),
                        context);

                    context.Response.StatusCode =
                        problem.Status ?? StatusCodes.Status401Unauthorized;

                    await context.Response.WriteAsJsonAsync(
                        problem,
                        options: null,
                        contentType: ApiProblemDetails.ContentType,
                        cancellationToken: context.RequestAborted);

                    return;
                }
            }
        }

        await _next(context);
    }
}
