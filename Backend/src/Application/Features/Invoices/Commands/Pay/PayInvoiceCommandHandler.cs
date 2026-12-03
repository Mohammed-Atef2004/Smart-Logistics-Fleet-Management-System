using Domain.Invoices;

namespace Application.Features.Invoices.Commands.Pay
{
    public sealed class PayInvoiceCommandHandler : IRequestHandler<PayInvoiceCommand, Result>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IInvoiceRepository _invoiceRepository;

        public PayInvoiceCommandHandler(
            IUnitOfWork unitOfWork,
            IInvoiceRepository invoiceRepository)
        {
            _unitOfWork = unitOfWork;
            _invoiceRepository = invoiceRepository;
        }

        public async Task<Result> Handle(
            PayInvoiceCommand request,
            CancellationToken cancellationToken)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
            if (invoice is null)
                return Result.Failure(InvoiceErrors.NotFound);

            var result = invoice.Pay();
            if (result.IsFailure)
                return result;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
