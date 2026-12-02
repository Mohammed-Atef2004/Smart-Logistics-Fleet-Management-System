using Domain.Invoices;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Invoices.Queries.GetAll
{
    public sealed class GetAllInvoicesQueryHandler
        : IRequestHandler<GetAllInvoicesQuery, Result<IReadOnlyList<InvoiceSummaryResponse>>>
    {
        private readonly IInvoiceRepository _invoiceRepository;

        public GetAllInvoicesQueryHandler(IInvoiceRepository invoiceRepository)
            => _invoiceRepository = invoiceRepository;

        public async Task<Result<IReadOnlyList<InvoiceSummaryResponse>>> Handle(
            GetAllInvoicesQuery request,
            CancellationToken cancellationToken)
        {
            var invoices = await _invoiceRepository.EntityQuery
                .OrderByDescending(invoice => invoice.CreatedAt)
                .ToListAsync(cancellationToken);

            var response = invoices
                .Select(invoice => new InvoiceSummaryResponse(
                    invoice.Id.Id,
                    invoice.Status.ToString(),
                    invoice.TotalPrice,
                    invoice.Items.Count))
                .ToList();

            return Result<IReadOnlyList<InvoiceSummaryResponse>>.Success(response);
        }
    }
}
