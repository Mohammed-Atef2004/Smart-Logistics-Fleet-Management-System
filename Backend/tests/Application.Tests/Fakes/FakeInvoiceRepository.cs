using Domain.Invoices;
using Domain.Invoices.ValueObjects;

namespace Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IInvoiceRepository"/> for handler tests. Entities are
/// stored and returned by reference so tests can assert on aggregate state
/// after a handler runs (same tracking semantics as EF Core).
/// </summary>
public sealed class FakeInvoiceRepository : IInvoiceRepository
{
    private readonly Dictionary<Guid, Invoice> _invoices = [];

    public List<Invoice> Added { get; } = [];

    public int TrackedLookups { get; private set; }

    public IQueryable<Invoice> EntityQuery => _invoices.Values.AsAsyncQueryable();

    public FakeInvoiceRepository(params Invoice[] seed)
    {
        foreach (var invoice in seed)
            _invoices[invoice.Id.Id] = invoice;
    }

    public void Seed(Invoice invoice) => _invoices[invoice.Id.Id] = invoice;

    public Task<Invoice?> GetByIdAsync(
        InvoiceId id,
        CancellationToken cancellationToken = default)
    {
        TrackedLookups++;
        return Task.FromResult(_invoices.TryGetValue(id.Id, out var invoice) ? invoice : null);
    }

    public Task AddAsync(Invoice entity)
    {
        _invoices[entity.Id.Id] = entity;
        Added.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Invoice entity) => _invoices[entity.Id.Id] = entity;

    public Task<int> CountAsync() => Task.FromResult(_invoices.Count);
}
