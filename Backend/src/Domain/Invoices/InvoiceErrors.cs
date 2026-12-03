using Domain.SharedKernel;

namespace Domain.Invoices;

/// <summary>
/// Single source of truth for invoice errors. Codes that describe a state
/// conflict (<c>NotDraft</c>, <c>Paid</c>, <c>NotIssued</c>, ...) are mapped to
/// 409 by the API; validation codes fall back to 400.
/// </summary>
public static class InvoiceErrors
{
    public static readonly Error NotFound =
        new("Invoice.NotFound", "Invoice was not found.");

    public static readonly Error InvalidId =
        new("Invoice.InvalidId", "A valid invoice identifier is required.");

    public static readonly Error NotDraft =
        new("Invoice.NotDraft", "Only a draft invoice can be modified.");

    public static readonly Error Empty =
        new("Invoice.Empty", "An invoice must contain at least one item before it can be issued.");

    public static readonly Error EmptyItemDescription =
        new("Invoice.EmptyItemDescription", "Invoice item description is required.");

    public static readonly Error DescriptionTooLong =
        new("Invoice.DescriptionTooLong", "Invoice item description cannot exceed 500 characters.");

    public static readonly Error InvalidPrice =
        new("Invoice.InvalidPrice", "Invoice item price must be greater than zero.");

    public static readonly Error InvalidQuantity =
        new("Invoice.InvalidQuantity", "Invoice item quantity must be greater than zero.");

    public static readonly Error AmountOverflow =
        new("Invoice.AmountOverflow", "The invoice line total exceeds the supported range.");

    public static readonly Error Paid =
        new("Invoice.Paid", "Invoice is already paid.");

    public static readonly Error NotIssued =
        new("Invoice.NotIssued", "Only an issued invoice can be paid.");

    public static readonly Error AlreadyCancelled =
        new("Invoice.AlreadyCancelled", "Invoice is already cancelled.");
}
