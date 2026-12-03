using Domain.Invoices.ValueObjects;

namespace Application.Features.Invoices.Commands.AddItem
{
    public sealed record AddInvoiceItemCommand(
        InvoiceId InvoiceId,
        string Description,
        decimal Price,
        int Quantity) : IRequest<Result>;
}
