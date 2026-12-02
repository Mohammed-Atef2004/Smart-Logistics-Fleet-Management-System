namespace Application.Features.Invoices.Queries.GetAll
{
    public sealed record GetAllInvoicesQuery
        : IRequest<Result<IReadOnlyList<InvoiceSummaryResponse>>>;
}
