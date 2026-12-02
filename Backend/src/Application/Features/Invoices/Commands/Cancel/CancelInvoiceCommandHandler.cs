using Domain.Invoices;

namespace Application.Features.Invoices.Commands.Cancel
{
    public sealed class CancelInvoiceCommandHandler : IRequestHandler<CancelInvoiceCommand, Result>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IInvoiceRepository _invoiceRepository;

        public CancelInvoiceCommandHandler(
            IUnitOfWork unitOfWork,
            IInvoiceRepository invoiceRepository)
        {
            _unitOfWork = unitOfWork;
            _invoiceRepository = invoiceRepository;
        }

        public async Task<Result> Handle(
            CancelInvoiceCommand request,
            CancellationToken cancellationToken)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
            if (invoice is null)
                return Result.Failure(InvoiceErrors.NotFound);

            var result = invoice.Cancel();
            if (result.IsFailure)
                return result;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
