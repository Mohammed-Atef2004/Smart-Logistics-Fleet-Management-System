using Domain.SharedKernel;

namespace Domain.Invoices;

/// <summary>
/// A line on an invoice. It is created only through the aggregate and carries
/// no behaviour of its own beyond a validated price and quantity.
/// </summary>
public sealed class InvoiceItem
{
    public const int MaxDescriptionLength = 500;

    public string Description { get; private set; } = default!;
    public decimal Price { get; private set; }
    public int Quantity { get; private set; }

    /// <summary>Price multiplied by quantity. Computed, never persisted.</summary>
    public decimal LineTotal => Price * Quantity;

    private InvoiceItem() { } // EF Core

    private InvoiceItem(string description, decimal price, int quantity)
    {
        Description = description;
        Price = price;
        Quantity = quantity;
    }

    internal static Result<InvoiceItem> Create(string description, decimal price, int quantity)
    {
        var normalizedDescription = description?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedDescription))
            return Result<InvoiceItem>.Failure(InvoiceErrors.EmptyItemDescription);

        if (normalizedDescription.Length > MaxDescriptionLength)
            return Result<InvoiceItem>.Failure(InvoiceErrors.DescriptionTooLong);

        if (price <= 0)
            return Result<InvoiceItem>.Failure(InvoiceErrors.InvalidPrice);

        if (quantity <= 0)
            return Result<InvoiceItem>.Failure(InvoiceErrors.InvalidQuantity);

        // Guard the multiplication before it can overflow.
        if (price > decimal.MaxValue / quantity)
            return Result<InvoiceItem>.Failure(InvoiceErrors.AmountOverflow);

        return Result<InvoiceItem>.Success(
            new InvoiceItem(normalizedDescription, price, quantity));
    }
}
