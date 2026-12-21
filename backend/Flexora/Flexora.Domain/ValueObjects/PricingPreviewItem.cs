using Flexora.Domain.Enums;

namespace Flexora.Domain.ValueObjects;

public sealed record PricingPreviewItem(
    Guid FeatureId,
    Guid FeaturePriceId,
    string FeatureCode,
    string FeatureName,
    decimal UnitPrice,
    FeatureChangeType ChangeType
)
{
    public decimal PriceDifference => ChangeType switch
    {
        FeatureChangeType.Added => UnitPrice,

        FeatureChangeType.Removed => -UnitPrice,

        FeatureChangeType.Retained => 0m,

        _ => throw new InvalidOperationException(
            "Invalid feature change type.")
    };
}