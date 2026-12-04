namespace Infrastructure.Persistence.Outbox;

/// <summary>
/// Durable record of a domain event that must be dispatched after the
/// transaction that produced it commits. Rows are written in the same
/// <c>SaveChanges</c> call as the aggregate change, so the event and the state
/// change commit atomically.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Assembly-qualified CLR type of the domain event.</summary>
    public string Type { get; set; } = default!;

    /// <summary>Serialized event payload (JSON).</summary>
    public string Content { get; set; } = default!;

    public DateTime OccurredOnUtc { get; set; }

    public DateTime? ProcessedOnUtc { get; set; }

    public string? Error { get; set; }

    public int RetryCount { get; set; }

    /// <summary>
    /// Earliest time the worker may retry this message. Used for exponential
    /// back-off after a handler failure.
    /// </summary>
    public DateTime NextAttemptOnUtc { get; set; }
}
