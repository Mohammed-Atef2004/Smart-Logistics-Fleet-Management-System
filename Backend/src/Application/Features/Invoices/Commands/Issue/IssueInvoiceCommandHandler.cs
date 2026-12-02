using Domain.Invoices;

namespace Application.Features.Invoices.Commands.Issue
{
    public sealed class IssueInvoiceCommandHandler : IRequestHandler<IssueInvoiceCommand, Result>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IInvoiceRepository _invoiceRepository;

        public IssueInvoiceCommandHandler(
            IUnitOfWork unitOfWork,
            IInvoiceRepository invoiceRepository)
        {
            _unitOfWork = unitOfWork;
            _invoiceRepository = invoiceRepository;
        }

        public async Task<Result> Handle(
            IssueInvoiceCommand request,
            CancellationToken cancellationToken)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
            if (invoice is null)
                return Result.Failure(InvoiceErrors.NotFound);

            var result = invoice.Issue();
            if (result.IsFailure)
                return result;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
