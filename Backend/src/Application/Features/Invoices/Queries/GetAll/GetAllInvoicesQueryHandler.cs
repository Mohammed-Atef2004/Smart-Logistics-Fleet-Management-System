using Domain.Invoices;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Invoices.Queries.GetAll
{
    public sealed class GetAllInvoicesQueryHandler
        : IRequestHandler<GetAllInvoicesQuery, Result<PagedResult<InvoiceSummaryResponse>>>
    {
        private readonly IInvoiceRepository _invoiceRepository;

        public GetAllInvoicesQueryHandler(IInvoiceRepository invoiceRepository)
            => _invoiceRepository = invoiceRepository;

        public async Task<Result<PagedResult<InvoiceSummaryResponse>>> Handle(
            GetAllInvoicesQuery request,
            CancellationToken cancellationToken)
        {
            var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

            var query = _invoiceRepository.EntityQuery
                .OrderByDescending(invoice => invoice.CreatedAt);

            var totalCount = await query.CountAsync(cancellationToken);

            var invoices = await query
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);

            var response = invoices
                .Select(invoice => new InvoiceSummaryResponse(
                    invoice.Id.Id,
                    invoice.Status.ToString(),
                    invoice.TotalPrice,
                    invoice.Items.Count))
                .ToList();

            return Result<PagedResult<InvoiceSummaryResponse>>.Success(
                new PagedResult<InvoiceSummaryResponse>(
                    response,
                    page.PageNumber,
                    page.PageSize,
                    totalCount));
        }
    }
}
