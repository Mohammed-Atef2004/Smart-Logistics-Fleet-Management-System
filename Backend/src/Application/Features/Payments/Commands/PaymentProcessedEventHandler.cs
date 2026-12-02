using Domain.Invoices;
using Domain.Payments.Events;

namespace Application.Payments.EventHandlers;

/// <summary>
/// Marks the invoice as paid when its payment is processed.
/// The read must be tracked (the generic query root is no-tracking) and the
/// aggregate result must be observed: a payment event can arrive after the
/// invoice was already paid or cancelled.
/// </summary>
public sealed class PaymentProcessedEventHandler : INotificationHandler<PaymentProcessedEvent>
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<PaymentProcessedEventHandler> _logger;

    public PaymentProcessedEventHandler(
        IInvoiceRepository invoiceRepository,
        IUnitOfWork unitOfWork,
        ILogger<PaymentProcessedEventHandler> logger)
    {
        _invoiceRepository = invoiceRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Handle(
        PaymentProcessedEvent notification,
        CancellationToken cancellationToken)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(
            notification.InvoiceId,
            cancellationToken);

        if (invoice is null)
        {
            _logger.LogWarning(
                "Payment {PaymentId} references unknown invoice {InvoiceId}.",
                notification.PaymentId,
                notification.InvoiceId);

            return;
        }

        var result = invoice.Pay();

        if (result.IsFailure)
        {
            _logger.LogWarning(
                "Could not mark invoice {InvoiceId} as paid for payment {PaymentId}: {Code}.",
                notification.InvoiceId,
                notification.PaymentId,
                result.Error.Code);

            return;
        }

        _invoiceRepository.Update(invoice);
        await _unitOfWork.CompleteAsync(cancellationToken);
    }
}
