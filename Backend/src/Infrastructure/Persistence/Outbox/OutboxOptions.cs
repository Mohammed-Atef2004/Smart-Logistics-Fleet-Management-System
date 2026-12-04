namespace Infrastructure.Persistence.Outbox;

/// <summary>
/// Tuning knobs for the outbox dispatcher. All values have safe defaults so
/// the worker runs without any configuration.
/// </summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    /// <summary>When false the worker is not started (useful for tests/tools).</summary>
    public bool Enabled { get; set; } = true;

    public int BatchSize { get; set; } = 20;

    public int PollingIntervalSeconds { get; set; } = 5;

    /// <summary>After this many failed attempts a message is left for inspection.</summary>
    public int MaxRetries { get; set; } = 10;

    /// <summary>Base delay for exponential back-off between attempts.</summary>
    public int RetryBaseDelaySeconds { get; set; } = 10;

    /// <summary>Upper bound for the exponential back-off.</summary>
    public int RetryMaxDelaySeconds { get; set; } = 3600;
}
