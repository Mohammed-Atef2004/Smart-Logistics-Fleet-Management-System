using API.Exceptions.Mappings;
using System.Diagnostics;

namespace API.Exceptions;

/// <summary>
/// Registers the global exception handler and its exception mappings.
/// Add a new mapping by creating an <see cref="IExceptionMapping"/> and adding
/// one line here; the handler itself stays untouched.
/// </summary>
public static class ExceptionHandlingExtensions
{
    public static IServiceCollection AddGlobalExceptionHandling(this IServiceCollection services)
    {
        // Provides the framework fallback used when a handler declines to
        // write a response, and keeps problem-details services available.
        // The same trace identifier is added to the fallback payload so every
        // error response can be correlated with the server logs.
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
            };
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Order is not significant today because the mappings are disjoint;
        // the handler still evaluates them in registration order.
        services.AddSingleton<IExceptionMapping, ValidationExceptionMapping>();
        services.AddSingleton<IExceptionMapping, BadRequestExceptionMapping>();
        services.AddSingleton<IExceptionMapping, NotFoundExceptionMapping>();
        services.AddSingleton<IExceptionMapping, ForbiddenExceptionMapping>();
        services.AddSingleton<IExceptionMapping, ConflictExceptionMapping>();
        services.AddSingleton<IExceptionMapping, TimeoutExceptionMapping>();

        return services;
    }
}
