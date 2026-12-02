using Domain.Payments;
using Domain.Payments.Enums;
using Domain.Payments.Errors;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Payments.Queries;

public record GetPaymentHistoryQuery(
    Guid? InvoiceId = null,
    string? Status = null
) : IRequest<Result<IReadOnlyList<PaymentListItemDto>>>;

public sealed class GetPaymentHistoryHandler
    : IRequestHandler<GetPaymentHistoryQuery, Result<IReadOnlyList<PaymentListItemDto>>>
{
    private readonly IPaymentRepository _paymentRepository;

    public GetPaymentHistoryHandler(IPaymentRepository paymentRepository)
    {
        _paymentRepository = paymentRepository;
    }

    public async Task<Result<IReadOnlyList<PaymentListItemDto>>> Handle(
        GetPaymentHistoryQuery query,
        CancellationToken cancellationToken)
    {
        PaymentStatus? statusFilter = null;

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            // Enum.TryParse alone accepts numeric strings such as "99".
            if (!Enum.TryParse<PaymentStatus>(query.Status, ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed))
                return Result<IReadOnlyList<PaymentListItemDto>>.Failure(
                    PaymentErrors.InvalidStatus);

            statusFilter = parsed;
        }

        var payments = _paymentRepository.Query;

        if (query.InvoiceId.HasValue)
            payments = payments.Where(p => p.InvoiceId.Id == query.InvoiceId.Value);

        if (statusFilter.HasValue)
            payments = payments.Where(p => p.Status == statusFilter.Value);

        var result = await payments
            .OrderByDescending(p => p.Transaction!.ProcessedAt)
            .ToListAsync(cancellationToken);

        var response = result
            .Select(p => new PaymentListItemDto(
                Id: p.Id.Value,
                InvoiceId: p.InvoiceId.Id,
                Amount: p.Amount,
                Status: p.Status.ToString(),
                PaymentMethodType: p.Method.Type,
                ProcessedAt: p.Transaction?.ProcessedAt))
            .ToList();

        return Result<IReadOnlyList<PaymentListItemDto>>.Success(response);
    }
}
