namespace Flexora.Domain.ValueObjects;

public sealed record SubscriptionFeatureSnapshot(
    Guid FeatureId,
    Guid FeaturePriceId,
    string FeatureCode,
    string FeatureName,
    decimal UnitPrice
);