using Domain.Invoices.ValueObjects;

namespace Application.Features.Invoices.Commands.Issue
{
    public sealed record IssueInvoiceCommand(InvoiceId InvoiceId) : IRequest<Result>;
}
