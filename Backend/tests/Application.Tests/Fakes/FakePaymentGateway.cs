using Domain.Payments;

namespace Application.Tests.Fakes;

/// <summary>Deterministic <see cref="IPaymentGateway"/> for handler tests.</summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly PaymentGatewayResult _result;

    public FakePaymentGateway(PaymentGatewayResult? result = null)
        => _result = result ?? new PaymentGatewayResult(true, "TXN-TEST-1");

    public int Calls { get; private set; }

    public Task<PaymentGatewayResult> ProcessAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(_result);
    }
}
