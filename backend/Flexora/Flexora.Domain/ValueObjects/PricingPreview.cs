using Flexora.Domain.Enums;

namespace Flexora.Domain.ValueObjects;

public sealed class PricingPreview
{
    public decimal CurrentAmount { get; }

    public decimal NewAmount { get; }

    public decimal AmountDifference
        => NewAmount - CurrentAmount;

    public string Currency { get; }

    public BillingCycle BillingCycle { get; }

    public DateTimeOffset CalculatedAt { get; }

    public IReadOnlyList<PricingPreviewItem> Items { get; }

    public bool IsUpgrade
        => AmountDifference > 0;

    public bool IsDowngrade
        => AmountDifference < 0;

    public bool HasChanges
        => Items.Any(item =>
            item.ChangeType != FeatureChangeType.Retained);

    public int AddedFeatureCount
        => Items.Count(item =>
            item.ChangeType == FeatureChangeType.Added);

    public int RemovedFeatureCount
        => Items.Count(item =>
            item.ChangeType == FeatureChangeType.Removed);

    public int RetainedFeatureCount
        => Items.Count(item =>
            item.ChangeType == FeatureChangeType.Retained);

    internal PricingPreview(
        decimal currentAmount,
        string currency,
        BillingCycle billingCycle,
        DateTimeOffset calculatedAt,
        IEnumerable<PricingPreviewItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (currentAmount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentAmount));
        }

        var previewItems = items.ToList();

        var newAmount = previewItems
            .Where(item =>
                item.ChangeType != FeatureChangeType.Removed)
            .Sum(item => item.UnitPrice);

        if (newAmount > 9999999999.99m)
        {
            throw new InvalidOperationException(
                "Subscription amount exceeds the supported maximum.");
        }

        CurrentAmount = currentAmount;

        NewAmount = newAmount;

        Currency = currency;

        BillingCycle = billingCycle;

        CalculatedAt = calculatedAt.ToUniversalTime();

        Items = previewItems.AsReadOnly();
    }
}