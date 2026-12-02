using Domain.Invoices.ValueObjects;
using Domain.Payments;
using Domain.Payments.Enums;
using Domain.Payments.Errors;
using Domain.Payments.ValueObjects;
using FluentAssertions;

namespace Domain.Tests.Payments;

/// <summary>
/// Guards added while hardening the Payment aggregate and PaymentMethod:
/// invalid input is rejected before mutation, references/reasons are trimmed
/// and every transition returns a Result.
/// </summary>
public class PaymentHardeningTests
{
    private static Payment NewPayment(decimal amount = 100)
    {
        var method = PaymentMethod.Cash().Value;
        return Payment.Create(new InvoiceId(Guid.NewGuid()), amount, method).Value;
    }

    // ───────────────────────── Create ─────────────────────────

    [Fact]
    public void Create_Valid_Should_StartPending()
    {
        var payment = NewPayment();

        payment.Status.Should().Be(PaymentStatus.Pending);
        payment.Transaction.Should().BeNull();
        payment.Amount.Should().Be(100);
    }

    [Fact]
    public void Create_WithZeroAmount_Should_Fail()
    {
        var result = Payment.Create(
            new InvoiceId(Guid.NewGuid()), 0, PaymentMethod.Cash().Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.AmountMustBePositive);
    }

    [Fact]
    public void Create_WithNullInvoice_Should_Fail()
    {
        var result = Payment.Create(null!, 100, PaymentMethod.Cash().Value);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.InvalidInvoice);
    }

    [Fact]
    public void Create_WithNullMethod_Should_Fail()
    {
        var result = Payment.Create(
            new InvoiceId(Guid.NewGuid()), 100, null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.InvalidMethod);
    }

    // ───────────────────────── Process / Fail ─────────────────────────

    [Fact]
    public void Process_Should_SetProcessed_AndTrimReference()
    {
        var payment = NewPayment();

        var result = payment.Process("  TXN-1  ");

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Processed);
        payment.Transaction!.TransactionReference.Should().Be("TXN-1");
        payment.Transaction.FailureReason.Should().BeNull();
    }

    [Fact]
    public void Process_WithBlankReference_Should_Fail_WithoutMutating()
    {
        var payment = NewPayment();

        var result = payment.Process("   ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.InvalidReference);
        payment.Status.Should().Be(PaymentStatus.Pending);
    }

    [Fact]
    public void Process_Twice_Should_Fail()
    {
        var payment = NewPayment();
        payment.Process("TXN-1");

        var result = payment.Process("TXN-2");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.NotPending);
        payment.Transaction!.TransactionReference.Should().Be("TXN-1");
    }

    [Fact]
    public void Fail_Should_SetFailed_AndTrimReason()
    {
        var payment = NewPayment();

        var result = payment.Fail("TXN-X", "  Insufficient funds  ");

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.Transaction!.FailureReason.Should().Be("Insufficient funds");
    }

    [Fact]
    public void Fail_WithBlankReason_Should_Fail_WithoutMutating()
    {
        var payment = NewPayment();

        var result = payment.Fail("TXN-X", "   ");

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.InvalidReason);
        payment.Status.Should().Be(PaymentStatus.Pending);
    }

    // ───────────────────────── Refund ─────────────────────────

    [Fact]
    public void Refund_ProcessedPayment_Should_SetRefunded()
    {
        var payment = NewPayment();
        payment.Process("TXN-1");

        var result = payment.Refund();

        result.IsSuccess.Should().BeTrue();
        payment.Status.Should().Be(PaymentStatus.Refunded);
    }

    [Fact]
    public void Refund_PendingPayment_Should_Fail()
    {
        var payment = NewPayment();

        var result = payment.Refund();

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(PaymentErrors.CannotRefundUnprocessed);
        payment.Status.Should().Be(PaymentStatus.Pending);
    }

    // ───────────────────────── PaymentMethod ─────────────────────────

    [Fact]
    public void PaymentMethod_Should_CanonicaliseType_CaseInsensitively()
    {
        var result = PaymentMethod.Create("creditcard", "Visa", "1234");

        result.IsSuccess.Should().BeTrue();
        result.Value.Type.Should().Be("CreditCard");
    }

    [Fact]
    public void PaymentMethod_UnknownType_Should_Fail()
    {
        PaymentMethod.Create("PayPal").Error.Should().Be(PaymentErrors.InvalidMethod);
    }

    [Fact]
    public void PaymentMethod_CreditCardWithoutProvider_Should_Fail()
    {
        PaymentMethod.Create("CreditCard", null, "1234").Error
            .Should().Be(PaymentErrors.ProviderRequired);
    }

    [Fact]
    public void PaymentMethod_CreditCardWithNonNumericLast4_Should_Fail()
    {
        PaymentMethod.Create("CreditCard", "Visa", "12a4").Error
            .Should().Be(PaymentErrors.InvalidCard);
    }

    [Fact]
    public void PaymentMethod_Cash_Should_IgnoreCardData()
    {
        var result = PaymentMethod.Create("Cash", "Visa", "1234");

        result.IsSuccess.Should().BeTrue();
        result.Value.Last4Digits.Should().BeNull();
    }
}
