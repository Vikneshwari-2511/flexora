using Flexora.Domain.Common;
using Flexora.Domain.Enums;

namespace Flexora.Domain.Entities.Subscriptions;

public class FeaturePrice : AuditableEntity
{
    public Guid FeatureId { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public BillingCycle BillingCycle { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset? EffectiveTo { get; private set; }

    public Feature Feature { get; private set; } = null!;

    private FeaturePrice()
    {
    }

    internal FeaturePrice(
        Guid featureId,
        decimal amount,
        BillingCycle billingCycle,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo,
        string currency)
    {
        if (featureId == Guid.Empty)
        {
            throw new ArgumentException(
                "Feature ID is required.",
                nameof(featureId));
        }

        ValidateAmount(amount);
        ValidateBillingCycle(billingCycle);

        if (effectiveFrom == default)
        {
            throw new ArgumentException(
                "Effective start date is required.",
                nameof(effectiveFrom));
        }

        if (effectiveTo.HasValue &&
            effectiveTo.Value <= effectiveFrom)
        {
            throw new ArgumentException(
                "End date must be after the start date.",
                nameof(effectiveTo));
        }

        FeatureId = featureId;
        Amount = amount;
        Currency = NormalizeCurrency(currency);
        BillingCycle = billingCycle;
        EffectiveFrom = effectiveFrom.ToUniversalTime();
        EffectiveTo = effectiveTo?.ToUniversalTime();
    }

    public bool IsEffective(DateTimeOffset asOf)
    {
        return asOf >= EffectiveFrom &&
               (!EffectiveTo.HasValue ||
                asOf < EffectiveTo.Value);
    }

    internal bool Overlaps(
        DateTimeOffset start,
        DateTimeOffset? end)
    {
        return (!EffectiveTo.HasValue ||
                start < EffectiveTo.Value)
               &&
               (!end.HasValue ||
                EffectiveFrom < end.Value);
    }

    internal void EndAt(DateTimeOffset endDate)
    {
        if (endDate <= EffectiveFrom)
        {
            throw new ArgumentException(
                "End date must be after the start date.",
                nameof(endDate));
        }

        if (EffectiveTo.HasValue &&
            endDate > EffectiveTo.Value)
        {
            throw new InvalidOperationException(
                "Cannot extend an existing price period.");
        }

        EffectiveTo = endDate.ToUniversalTime();
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Price cannot be negative.");
        }

        if (amount > 9999999999.99m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Price exceeds the supported maximum.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(
                "Price cannot contain more than two decimal places.",
                nameof(amount));
        }
    }

    private static void ValidateBillingCycle(
        BillingCycle billingCycle)
    {
        if (!Enum.IsDefined(billingCycle))
        {
            throw new ArgumentOutOfRangeException(
                nameof(billingCycle),
                "Invalid billing cycle.");
        }
    }

    private static string NormalizeCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException(
                "Currency is required.",
                nameof(currency));
        }

        currency = currency.Trim().ToUpperInvariant();

        if (currency.Length != 3 ||
            currency.Any(character =>
                character < 'A' || character > 'Z'))
        {
            throw new ArgumentException(
                "Currency must contain three alphabetic characters.",
                nameof(currency));
        }

        return currency;
    }
}