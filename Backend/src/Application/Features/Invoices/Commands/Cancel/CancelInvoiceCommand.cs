using Domain.Invoices.ValueObjects;

namespace Application.Features.Invoices.Commands.Cancel
{
    public sealed record CancelInvoiceCommand(InvoiceId InvoiceId) : IRequest<Result>;
}
