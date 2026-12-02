using Domain.Claims.Errors;
using Domain.SharedKernel;

namespace Domain.Claims.ValueObjects;

/// <summary>
/// Monetary amount with a 3-letter currency code.
///
/// <see cref="Of"/> keeps the original fail-fast behaviour for programmer
/// errors (and is used by value-object tests), while <see cref="TryCreate"/> is
/// the Result-returning path used by the application layer so invalid API input
/// never turns into an unhandled exception.
/// </summary>
public sealed record ClaimAmount
{
    public const int CurrencyLength = 3;

    public decimal Value { get; }
    public string Currency { get; }

    private ClaimAmount(decimal value, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency cannot be empty");

        if (currency.Trim().Length > CurrencyLength)
            throw new ArgumentException("Currency must be 3 characters");

        if (value < 0)
            throw new ArgumentException("Amount cannot be negative");

        Value = decimal.Round(value, 2);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static ClaimAmount Of(decimal value, string currency)
        => new(value, currency);

    /// <summary>Validates external input and returns a failure instead of throwing.</summary>
    public static Result<ClaimAmount> TryCreate(decimal value, string? currency)
    {
        if (value < 0)
            return Result<ClaimAmount>.Failure(ClaimErrors.InvalidAmount);

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length > CurrencyLength)
            return Result<ClaimAmount>.Failure(ClaimErrors.InvalidCurrency);

        return Result<ClaimAmount>.Success(new ClaimAmount(value, currency));
    }

    public bool IsPositive() => Value > 0;

    public bool HasSameCurrencyAs(ClaimAmount other) => Currency == other.Currency;

    public bool IsGreaterThan(ClaimAmount other)
        => EnsureSameCurrency(other) && Value > other.Value;

    public ClaimAmount Add(ClaimAmount other)
    {
        EnsureSameCurrency(other);
        return new ClaimAmount(Value + other.Value, Currency);
    }

    public ClaimAmount Subtract(ClaimAmount other)
    {
        EnsureSameCurrency(other);

        if (other.Value > Value)
            throw new InvalidOperationException("Cannot subtract greater amount");

        return new ClaimAmount(Value - other.Value, Currency);
    }

    private bool EnsureSameCurrency(ClaimAmount other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException("Currency mismatch");

        return true;
    }
}
