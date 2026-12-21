using Flexora.Domain.Common;
using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Domain.Interfaces;

namespace Flexora.Domain.Entities.Subscriptions;

public class Subscription : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }

    public SubscriptionStatus Status { get; private set; }

    public BillingCycle BillingCycle { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public decimal TotalAmount { get; private set; }

    public DateTimeOffset? StartDate { get; private set; }

    public DateTimeOffset? EndDate { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public DateTimeOffset? PausedAt { get; private set; }

    public Tenant Tenant { get; private set; } = null!;

    private readonly List<SubscriptionItem> _items = new();

    public IReadOnlyCollection<SubscriptionItem> Items
        => _items.AsReadOnly();

    private Subscription()
    {
    }

    public Subscription(
        Guid tenantId,
        BillingCycle billingCycle = BillingCycle.Monthly,
        string currency = "INR")
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID is required.",
                nameof(tenantId));
        }

        if (!Enum.IsDefined(billingCycle))
        {
            throw new ArgumentOutOfRangeException(
                nameof(billingCycle),
                "Invalid billing cycle.");
        }

        TenantId = tenantId;
        BillingCycle = billingCycle;
        Currency = NormalizeCurrency(currency);

        Status = SubscriptionStatus.Draft;
        TotalAmount = 0m;
    }

    public void Activate(
        IEnumerable<Feature> selectedFeatures,
        DateTimeOffset activatedAt)
    {
        if (Status != SubscriptionStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft subscriptions can be activated.");
        }

        ValidateTimestamp(activatedAt);

        ApplyFeatureSelection(selectedFeatures, activatedAt);

        Status = SubscriptionStatus.Active;
        StartDate = activatedAt.ToUniversalTime();
    }

    public void ChangeFeatures(
        IEnumerable<Feature> selectedFeatures,
        DateTimeOffset changedAt)
    {
        EnsureActiveSubscription();

        ValidateChangeTime(changedAt);

        ApplyFeatureSelection(selectedFeatures, changedAt);
    }

    public void Pause(DateTimeOffset pausedAt)
    {
        EnsureActiveSubscription();

        ValidateChangeTime(pausedAt);

        Status = SubscriptionStatus.Paused;
        PausedAt = pausedAt.ToUniversalTime();
    }

    public void Resume(DateTimeOffset resumedAt)
    {
        if (Status != SubscriptionStatus.Paused)
        {
            throw new InvalidOperationException(
                "Only paused subscriptions can be resumed.");
        }

        ValidateChangeTime(resumedAt);

        if (PausedAt.HasValue && resumedAt < PausedAt.Value)
        {
            throw new InvalidOperationException(
                "Resume date cannot be before the pause date.");
        }

        Status = SubscriptionStatus.Active;
        PausedAt = null;
    }

    public void Cancel(DateTimeOffset cancelledAt)
    {
        if (Status != SubscriptionStatus.Active &&
            Status != SubscriptionStatus.Paused)
        {
            throw new InvalidOperationException(
                "Only active or paused subscriptions can be cancelled.");
        }

        ValidateChangeTime(cancelledAt);

        if (PausedAt.HasValue && cancelledAt < PausedAt.Value)
        {
            throw new InvalidOperationException(
                "Cancellation cannot occur before the pause date.");
        }

        foreach (var item in _items.Where(x => x.IsActive))
        {
            item.Deactivate(cancelledAt);
        }

        Status = SubscriptionStatus.Cancelled;

        CancelledAt = cancelledAt.ToUniversalTime();
        EndDate = cancelledAt.ToUniversalTime();

        PausedAt = null;
        TotalAmount = 0m;
    }

    public bool HasFeature(Guid featureId)
    {
        if (Status != SubscriptionStatus.Active)
        {
            return false;
        }

        return _items.Any(item =>
            item.FeatureId == featureId &&
            item.IsActive);
    }

    public IReadOnlyCollection<SubscriptionItem> GetActiveItems()
    {
        return _items
            .Where(item => item.IsActive)
            .ToList()
            .AsReadOnly();
    }

    private void ApplyFeatureSelection(
        IEnumerable<Feature> selectedFeatures,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(selectedFeatures);

        var features = selectedFeatures.ToList();

        ValidateFeatureSelection(features);

        var selectedIds = features
            .Select(feature => feature.Id)
            .ToHashSet();

        var activeItems = _items
            .Where(item => item.IsActive)
            .ToDictionary(item => item.FeatureId);

        var newItems = new List<SubscriptionItem>();

        foreach (var feature in features)
        {
            if (activeItems.ContainsKey(feature.Id))
            {
                continue;
            }

            var price = feature.GetEffectivePrice(
                BillingCycle,
                effectiveAt,
                Currency);

            if (price is null)
            {
                throw new InvalidOperationException(
                    $"No valid price is available for {feature.Name}.");
            }

            var item = new SubscriptionItem(
                TenantId,
                Id,
                feature,
                price,
                effectiveAt);

            newItems.Add(item);
        }

        var retainedAmount = activeItems.Values
            .Where(item => selectedIds.Contains(item.FeatureId))
            .Sum(item => item.UnitPrice);

        var newAmount = newItems.Sum(item => item.UnitPrice);

        var calculatedTotal = retainedAmount + newAmount;

        if (calculatedTotal > 9999999999.99m)
        {
            throw new InvalidOperationException(
                "Subscription amount exceeds the supported maximum.");
        }

        var removedItems = activeItems.Values
            .Where(item => !selectedIds.Contains(item.FeatureId))
            .ToList();

        foreach (var item in removedItems)
        {
            item.Deactivate(effectiveAt);
        }

        _items.AddRange(newItems);

        TotalAmount = calculatedTotal;
    }

    private static void ValidateFeatureSelection(
        IReadOnlyCollection<Feature> features)
    {
        if (features.Count == 0)
        {
            throw new InvalidOperationException(
                "At least one feature must be selected.");
        }

        if (features.Any(feature => feature is null))
        {
            throw new ArgumentException(
                "Feature selection cannot contain null entries.");
        }

        if (features.Any(feature => !feature.IsActive))
        {
            throw new InvalidOperationException(
                "Inactive features cannot be selected.");
        }

        var selectedIds = features
            .Select(feature => feature.Id)
            .ToHashSet();

        if (selectedIds.Count != features.Count)
        {
            throw new InvalidOperationException(
                "Duplicate features are not allowed.");
        }

        var hasWebsite = features.Any(feature =>
            feature.Code == FeatureCodes.Website &&
            feature.IsBaseFeature);

        if (!hasWebsite)
        {
            throw new InvalidOperationException(
                "The base website feature is required.");
        }

        foreach (var feature in features)
        {
            foreach (var dependency in feature.Dependencies)
            {
                if (!selectedIds.Contains(
                    dependency.RequiredFeatureId))
                {
                    throw new InvalidOperationException(
                        $"A required dependency is missing for {feature.Name}.");
                }
            }
        }
    }

    private void EnsureActiveSubscription()
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                "Subscription must be active.");
        }
    }

    private void ValidateChangeTime(DateTimeOffset timestamp)
    {
        ValidateTimestamp(timestamp);

        if (StartDate.HasValue &&
            timestamp < StartDate.Value)
        {
            throw new InvalidOperationException(
                "Operation cannot occur before subscription activation.");
        }

        if (_items.Any(item =>
            timestamp < item.ActivatedAt ||
            (item.DeactivatedAt.HasValue &&
             timestamp < item.DeactivatedAt.Value)))
        {
            throw new InvalidOperationException(
                "Operation cannot precede an existing item change.");
        }
    }

    private static void ValidateTimestamp(
        DateTimeOffset timestamp)
    {
        if (timestamp == default)
        {
            throw new ArgumentException(
                "A valid operation timestamp is required.",
                nameof(timestamp));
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