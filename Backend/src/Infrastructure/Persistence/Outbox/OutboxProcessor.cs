using Domain.SharedKernel;
using Infrastructure.Persistence.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistence.Outbox;

/// <summary>
/// Dispatches domain events that were written to the outbox in the same
/// transaction as the aggregate change. Guarantees at-least-once delivery:
/// a crash after commit leaves the row unprocessed and the worker retries it
/// on the next poll. Handlers must therefore be idempotent.
/// </summary>
public sealed class OutboxProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OutboxOptions _options;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        IServiceScopeFactory scopeFactory,
        IOptions<OutboxOptions> options,
        ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Outbox processor is disabled by configuration.");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.PollingIntervalSeconds));
        _logger.LogInformation("Outbox processor started (batch={BatchSize}, interval={Interval}s)",
            _options.BatchSize, interval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                if (processed > 0)
                    continue; // Drain quickly while there is work.
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox processor iteration failed; retrying after {Interval}s",
                    interval.TotalSeconds);
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var now = DateTime.UtcNow;

        var messages = await db.OutboxMessages
            .Where(message =>
                message.ProcessedOnUtc == null &&
                message.RetryCount < _options.MaxRetries &&
                message.NextAttemptOnUtc <= now)
            .OrderBy(message => message.OccurredOnUtc)
            .Take(Math.Max(1, _options.BatchSize))
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
            return 0;

        var processed = 0;

        foreach (var message in messages)
        {
            try
            {
                var eventType = ResolveEventType(message.Type)
                    ?? throw new InvalidOperationException(
                        $"Outbox event type '{message.Type}' could not be resolved.");

                if (OutboxSerializer.Deserialize(message.Content, eventType) is not INotification domainEvent)
                    throw new InvalidOperationException(
                        $"Outbox payload for '{message.Type}' is not an INotification.");

                await mediator.Publish(domainEvent, cancellationToken);

                message.ProcessedOnUtc = DateTime.UtcNow;
                message.Error = null;
                processed++;

                _logger.LogInformation(
                    "Dispatched outbox message {MessageId} ({EventType})",
                    message.Id, eventType.Name);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = Truncate(ex.ToString(), 2000);
                message.NextAttemptOnUtc = DateTime.UtcNow.Add(CalculateDelay(message.RetryCount));

                _logger.LogError(ex,
                    "Outbox message {MessageId} ({EventType}) failed on attempt {Attempt}/{MaxAttempts}",
                    message.Id, message.Type, message.RetryCount, _options.MaxRetries);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return processed;
    }

    private static Type? ResolveEventType(string typeName)
    {
        var type = Type.GetType(typeName, throwOnError: false);
        if (type is not null)
            return type;

        // Fallback for payloads written before an assembly version change.
        var shortName = typeName.Split(',')[0].Trim();
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(shortName, throwOnError: false))
            .FirstOrDefault(candidate => candidate is not null);
    }

    private TimeSpan CalculateDelay(int attempt)
    {
        var seconds = _options.RetryBaseDelaySeconds * Math.Pow(2, Math.Max(0, attempt - 1));
        seconds = Math.Min(seconds, _options.RetryMaxDelaySeconds);
        return TimeSpan.FromSeconds(Math.Max(1, seconds));
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
