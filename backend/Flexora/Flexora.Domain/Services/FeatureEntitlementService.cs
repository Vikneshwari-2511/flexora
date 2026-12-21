using Flexora.Domain.Entities.Subscriptions;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;

namespace Flexora.Domain.Services;

public sealed class FeatureEntitlementService
{
    public bool HasFeatureAccess(
        Tenant tenant,
        Subscription subscription,
        string featureCode)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentNullException.ThrowIfNull(subscription);

        ArgumentException.ThrowIfNullOrWhiteSpace(featureCode);

        if (!CanUseSubscription(tenant, subscription))
        {
            return false;
        }

        var normalizedCode = featureCode
            .Trim()
            .ToUpperInvariant();

        var features = GetEligibleFeatures(subscription);

        return features.Any(feature =>
            feature.Code == normalizedCode);
    }

    public long GetEffectiveLimit(
        Tenant tenant,
        Subscription subscription,
        string limitCode,
        FeatureLimitUnit unit)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentNullException.ThrowIfNull(subscription);

        ArgumentException.ThrowIfNullOrWhiteSpace(limitCode);

        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentOutOfRangeException(
                nameof(unit));
        }

        if (!CanUseSubscription(tenant, subscription))
        {
            return 0;
        }

        var normalizedCode = limitCode
            .Trim()
            .ToUpperInvariant();

        var features = GetEligibleFeatures(subscription);

        return features
            .SelectMany(feature => feature.Limits)
            .Where(limit =>
                limit.LimitCode == normalizedCode &&
                limit.Unit == unit)
            .Select(limit => limit.LimitValue)
            .DefaultIfEmpty(0L)
            .Max();
    }

    public bool CanConsume(
        Tenant tenant,
        Subscription subscription,
        string limitCode,
        FeatureLimitUnit unit,
        long currentUsage,
        long requestedQuantity = 1)
    {
        if (currentUsage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUsage));
        }

        if (requestedQuantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedQuantity));
        }

        var limit = GetEffectiveLimit(
            tenant,
            subscription,
            limitCode,
            unit);

        return currentUsage <= limit &&
               requestedQuantity <= limit - currentUsage;
    }

    public long GetRemainingLimit(
        Tenant tenant,
        Subscription subscription,
        string limitCode,
        FeatureLimitUnit unit,
        long currentUsage)
    {
        if (currentUsage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUsage));
        }

        var limit = GetEffectiveLimit(
            tenant,
            subscription,
            limitCode,
            unit);

        return Math.Max(0L, limit - currentUsage);
    }

    public IReadOnlyCollection<string> GetEnabledFeatureCodes(
        Tenant tenant,
        Subscription subscription)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        ArgumentNullException.ThrowIfNull(subscription);

        if (!CanUseSubscription(tenant, subscription))
        {
            return Array.Empty<string>();
        }

        return GetEligibleFeatures(subscription)
            .Select(feature => feature.Code)
            .Distinct()
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
    }

    private static bool CanUseSubscription(
        Tenant tenant,
        Subscription subscription)
    {
        if (tenant.Id != subscription.TenantId)
        {
            return false;
        }

        if (tenant.Status != TenantStatus.Active)
        {
            return false;
        }

        return subscription.Status ==
               SubscriptionStatus.Active;
    }

    private static IReadOnlyCollection<Feature>
        GetEligibleFeatures(Subscription subscription)
    {
        var activeFeatures = subscription.Items
            .Where(item =>
                item.IsActive &&
                item.TenantId == subscription.TenantId &&
                item.SubscriptionId == subscription.Id &&
                item.Feature is not null &&
                item.Feature.Id == item.FeatureId &&
                item.Feature.IsActive)
            .Select(item => item.Feature)
            .DistinctBy(feature => feature.Id)
            .ToDictionary(feature => feature.Id);

        var eligibleFeatures = new List<Feature>();

        foreach (var feature in activeFeatures.Values)
        {
            var visiting = new HashSet<Guid>();

            if (AreDependenciesSatisfied(
                feature,
                activeFeatures,
                visiting))
            {
                eligibleFeatures.Add(feature);
            }
        }

        return eligibleFeatures.AsReadOnly();
    }

    private static bool AreDependenciesSatisfied(
        Feature feature,
        IReadOnlyDictionary<Guid, Feature> activeFeatures,
        HashSet<Guid> visiting)
    {
        if (!visiting.Add(feature.Id))
        {
            return false;
        }

        foreach (var dependency in feature.Dependencies)
        {
            if (!activeFeatures.TryGetValue(
                dependency.RequiredFeatureId,
                out var requiredFeature))
            {
                return false;
            }

            if (!AreDependenciesSatisfied(
                requiredFeature,
                activeFeatures,
                visiting))
            {
                return false;
            }
        }

        visiting.Remove(feature.Id);

        return true;
    }
}