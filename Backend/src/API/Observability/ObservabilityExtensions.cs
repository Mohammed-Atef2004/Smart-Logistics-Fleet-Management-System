using System.Reflection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace API.Observability;

/// <summary>
/// OpenTelemetry wiring for traces and metrics.
///
/// Instrumentation is always on, so every request produces an activity and the
/// log entries written inside it carry its trace/span ids. Exporting is opt-in:
/// without <c>Observability:OtlpEndpoint</c> nothing leaves the process, which
/// keeps local development and CI dependency-free. Point it at an OTLP
/// collector (Jaeger, Tempo, the OpenTelemetry Collector, ...) to ship data.
/// </summary>
public static class ObservabilityExtensions
{
    private const string DefaultServiceName = "slfms-api";

    public static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var otlpEndpoint = configuration["Observability:OtlpEndpoint"];
        var hasExporter = !string.IsNullOrWhiteSpace(otlpEndpoint);

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: configuration["Observability:ServiceName"] ?? DefaultServiceName,
                    serviceVersion: Assembly.GetExecutingAssembly().GetName().Version?.ToString(),
                    serviceInstanceId: Environment.MachineName)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = configuration["ASPNETCORE_ENVIRONMENT"] ?? "Production",
                }))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                        // Health probes fire constantly; tracing them would
                        // drown real traffic at the collector.
                        options.Filter = context =>
                            !context.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation();

                if (hasExporter)
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint!));
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();

                if (hasExporter)
                    metrics.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint!));
            });

        return services;
    }
}
