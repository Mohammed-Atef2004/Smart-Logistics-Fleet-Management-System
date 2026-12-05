using Domain.SharedKernel;
using Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Interceptors;

/// <summary>
/// Writes domain events to the <c>OutboxMessages</c> table in the same
/// transaction as the aggregate change. The <see cref="OutboxProcessor"/>
/// dispatches them after commit, so a crash between commit and dispatch can no
/// longer lose an event.
///
/// Flow:
///   SavingChanges       -> collect events from tracked aggregates, clear them
///                          from the aggregates, and add one OutboxMessage per
///                          event to the same DbContext (one atomic commit).
///   SaveChangesFailed   -> nothing to undo: no in-process side effects ran.
///
/// Handlers are invoked by the background worker, not here. Delivery is
/// at-least-once, so handlers must be idempotent.
/// </summary>
public sealed class DomainEventInterceptor : SaveChangesInterceptor
{
    private readonly ILogger<DomainEventInterceptor> _logger;

    public DomainEventInterceptor(ILogger<DomainEventInterceptor> logger)
    {
        _logger = logger;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        EnqueueOutboxMessages(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        EnqueueOutboxMessages(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void EnqueueOutboxMessages(DbContext? context)
    {
        if (context == null)
            return;

        var aggregates = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();

        if (aggregates.Count == 0)
            return;

        var outbox = context.Set<OutboxMessage>();
        var now = DateTime.UtcNow;
        var queued = 0;

        foreach (var aggregate in aggregates)
        {
            // Copy first: ClearDomainEvents() mutates the collection.
            var events = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in events)
            {
                var eventType = domainEvent.GetType();

                outbox.Add(new OutboxMessage
                {
                    Id = domainEvent.Id,
                    Type = eventType.AssemblyQualifiedName ?? eventType.FullName!,
                    Content = OutboxSerializer.Serialize(domainEvent, eventType),
                    OccurredOnUtc = domainEvent.OccurredOnUtc,
                    NextAttemptOnUtc = now,
                });

                queued++;
            }
        }

        _logger.LogDebug("Queued {Count} domain event(s) in the outbox", queued);
    }
}
