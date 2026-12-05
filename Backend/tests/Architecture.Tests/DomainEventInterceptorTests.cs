using Domain.SharedKernel;
using Infrastructure.Persistence.Interceptors;
using Infrastructure.Persistence.Outbox;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json;

namespace Architecture.Tests;

/// <summary>
/// Regression tests for <see cref="DomainEventInterceptor"/> and the outbox
/// contract: domain events must be persisted atomically with the state change
/// and dispatched only after a successful commit. A failed save must never
/// leave a dispatchable event behind.
/// </summary>
public class DomainEventInterceptorTests
{
    [Fact]
    public void SaveChanges_WithSuccessfulCommit_Should_WriteOutboxMessage()
    {
        using var context = CreateContext();

        var aggregate = new TestAggregate(Guid.NewGuid(), "first");
        aggregate.RaiseEvent();
        context.Add(aggregate);
        context.SaveChanges();

        var message = Assert.Single(context.OutboxMessages);
        Assert.Contains(nameof(TestDomainEvent), message.Type);
        Assert.Null(message.ProcessedOnUtc);
        Assert.Equal(0, message.RetryCount);
    }

    [Fact]
    public async Task SaveChangesAsync_WithSuccessfulCommit_Should_WriteOutboxMessage()
    {
        using var context = CreateContext();

        var aggregate = new TestAggregate(Guid.NewGuid(), "first");
        aggregate.RaiseEvent();
        context.Add(aggregate);
        await context.SaveChangesAsync();

        var message = Assert.Single(context.OutboxMessages);
        Assert.Null(message.ProcessedOnUtc);
    }

    [Fact]
    public async Task SaveChangesAsync_WithFailedCommit_Should_Not_WriteOutboxMessage()
    {
        using var context = CreateContext();

        // Seed a row that will collide with the next insert on the unique index.
        context.Add(new TestAggregate(Guid.NewGuid(), "duplicate"));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // This aggregate raises a domain event, but its save violates the
        // unique index on Name -> the commit fails.
        var failing = new TestAggregate(Guid.NewGuid(), "duplicate");
        failing.RaiseEvent();
        context.Add(failing);

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());

        // The commit failed -> no event may be queued for dispatch.
        context.ChangeTracker.Clear();
        Assert.Empty(context.OutboxMessages);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_ClearEventsFromAggregates()
    {
        using var context = CreateContext();

        var aggregate = new TestAggregate(Guid.NewGuid(), "cleared");
        aggregate.RaiseEvent();
        context.Add(aggregate);
        await context.SaveChangesAsync();

        Assert.Empty(aggregate.DomainEvents);
    }

    [Fact]
    public async Task SaveChangesAsync_Should_Not_PublishDomainEvents_Inline()
    {
        using var context = CreateContext();

        var aggregate = new TestAggregate(Guid.NewGuid(), "not-inline");
        aggregate.RaiseEvent();
        context.Add(aggregate);
        await context.SaveChangesAsync();

        // Delivery is the worker's job; the interceptor must not run handlers.
        Assert.Empty(TestDomainEventHandler.Published);
    }

    [Fact]
    public async Task OutboxPayload_Should_RoundTrip_WithOriginalIdentity()
    {
        using var context = CreateContext();

        var aggregate = new TestAggregate(Guid.NewGuid(), "round-trip");
        aggregate.RaiseEvent();
        context.Add(aggregate);
        await context.SaveChangesAsync();

        var message = Assert.Single(context.OutboxMessages);
        var type = Type.GetType(message.Type)!;
        var restored = (TestDomainEvent)JsonConvert.DeserializeObject(
            message.Content,
            type,
            new JsonSerializerSettings
            {
                ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor,
            })!;

        Assert.Equal("round-trip", restored.Name);
        Assert.Equal(aggregate.Id, restored.AggregateId);
        Assert.Equal(message.Id, restored.Id);
    }

    // ------------------------------------------------------------------

    private static TestDbContext CreateContext()
    {
        // xUnit does not reset static state between tests.
        TestDomainEventHandler.Published.Clear();

        // Fresh in-memory database per test.
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var services = new ServiceCollection();

        // MediatR 14's LicenseAccessor resolves ILoggerFactory on first use.
        services.AddLogging();
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestDomainEvent>());

        var interceptor = new DomainEventInterceptor(
            NullLogger<DomainEventInterceptor>.Instance);

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(interceptor)
            .Options;

        var context = new TestDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }
}

// ------------------------------------------------------------------
// Test doubles (defined here so they never leak into production code).
// ------------------------------------------------------------------

public sealed record TestDomainEvent(string Name) : DomainEvent
{
    // The outbox round-trip test needs the base identity to survive JSON.
    public Guid AggregateId { get; init; }
}

public sealed class TestAggregate : AggregateRoot<Guid>
{
    public string Name { get; set; } = string.Empty;

    public TestAggregate(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public void RaiseEvent()
        => AddDomainEvent(new TestDomainEvent(Name) { AggregateId = Id });
}

public sealed class TestDomainEventHandler : INotificationHandler<TestDomainEvent>
{
    public static readonly List<string> Published = new();

    public Task Handle(TestDomainEvent notification, CancellationToken cancellationToken)
    {
        Published.Add(notification.Name);
        return Task.CompletedTask;
    }
}

public sealed class TestDbContext : DbContext
{
    public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

    public DbSet<TestAggregate> Aggregates => Set<TestAggregate>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Unique index on Name is the deterministic way to make a REAL
        // database commit fail inside the tests.

        // DomainEvents are in-memory notifications, never persisted.
        modelBuilder.Ignore<DomainEvent>();
        modelBuilder.Entity<TestAggregate>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Type).IsRequired();
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.OccurredOnUtc).IsRequired();
            b.Property(x => x.NextAttemptOnUtc).IsRequired();
        });
    }
}
