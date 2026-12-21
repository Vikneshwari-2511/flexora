using Flexora.Domain.Common;
using Flexora.Domain.Interfaces;

namespace Flexora.Domain.Entities.Subscriptions;

public class SubscriptionItem : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }

    public Guid SubscriptionId { get; private set; }

    public Guid FeatureId { get; private set; }

    public Guid FeaturePriceId { get; private set; }

    public decimal UnitPrice { get; private set; }

    public DateTimeOffset ActivatedAt { get; private set; }

    public DateTimeOffset? DeactivatedAt { get; private set; }

    public bool IsActive => DeactivatedAt is null;

    public Subscription Subscription
    { get; private set; } = null!;

    public Feature Feature
    { get; private set; } = null!;

    public FeaturePrice FeaturePrice
    { get; private set; } = null!;

    private SubscriptionItem()
    {
    }

    internal SubscriptionItem(
        Guid tenantId,
        Guid subscriptionId,
        Feature feature,
        FeaturePrice featurePrice,
        DateTimeOffset activatedAt)
    {
        ArgumentNullException.ThrowIfNull(feature);
        ArgumentNullException.ThrowIfNull(featurePrice);

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID is required.",
                nameof(tenantId));
        }

        if (subscriptionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Subscription ID is required.",
                nameof(subscriptionId));
        }

        if (feature.Id != featurePrice.FeatureId)
        {
            throw new InvalidOperationException(
                "Price does not belong to the selected feature.");
        }

        if (!feature.IsActive)
        {
            throw new InvalidOperationException(
                "Inactive features cannot be selected.");
        }

        if (!featurePrice.IsEffective(activatedAt))
        {
            throw new InvalidOperationException(
                "The selected price is not currently effective.");
        }

        TenantId = tenantId;
        SubscriptionId = subscriptionId;

        FeatureId = feature.Id;
        FeaturePriceId = featurePrice.Id;

        Feature = feature;
        FeaturePrice = featurePrice;

        UnitPrice = featurePrice.Amount;
        ActivatedAt = activatedAt.ToUniversalTime();
    }

    internal void Deactivate(DateTimeOffset deactivatedAt)
    {
        if (!IsActive)
        {
            throw new InvalidOperationException(
                "Subscription item is already inactive.");
        }

        if (deactivatedAt < ActivatedAt)
        {
            throw new InvalidOperationException(
                "Deactivation cannot occur before activation.");
        }

        DeactivatedAt = deactivatedAt.ToUniversalTime();
    }
}