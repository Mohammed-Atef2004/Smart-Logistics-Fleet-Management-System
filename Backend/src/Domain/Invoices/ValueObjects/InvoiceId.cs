namespace Domain.Invoices.ValueObjects;

/// <summary>
/// Strongly-typed invoice identifier. <see cref="New"/> is used by the aggregate
/// and <see cref="From(Guid)"/> by the API/repository boundary.
/// </summary>
public sealed record InvoiceId(Guid Id)
{
    public static InvoiceId New() => new(Guid.NewGuid());

    public static InvoiceId From(Guid id) => new(id);
}
