using Domain.Invoices.ValueObjects;

namespace Application.Features.Invoices.Commands.Pay
{
    public sealed record PayInvoiceCommand(InvoiceId InvoiceId) : IRequest<Result>;
}
