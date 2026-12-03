using Domain.Invoices;

namespace Application.Features.Invoices.Commands.AddItem
{
    public sealed class AddInvoiceItemCommandHandler : IRequestHandler<AddInvoiceItemCommand, Result>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IInvoiceRepository _invoiceRepository;

        public AddInvoiceItemCommandHandler(
            IUnitOfWork unitOfWork,
            IInvoiceRepository invoiceRepository)
        {
            _unitOfWork = unitOfWork;
            _invoiceRepository = invoiceRepository;
        }

        public async Task<Result> Handle(
            AddInvoiceItemCommand request,
            CancellationToken cancellationToken)
        {
            // Write flow: EntityQuery is AsNoTracking, so mutate the tracked read.
            var invoice = await _invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
            if (invoice is null)
                return Result.Failure(InvoiceErrors.NotFound);

            var result = invoice.AddItem(request.Description, request.Price, request.Quantity);
            if (result.IsFailure)
                return result;

            _invoiceRepository.Update(invoice);
            await _unitOfWork.CompleteAsync(cancellationToken);

            return Result.Success();
        }
    }
}
