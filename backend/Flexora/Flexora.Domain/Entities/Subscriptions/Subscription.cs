using Flexora.Domain.Common;
using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Domain.Interfaces;
using Flexora.Domain.ValueObjects;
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
    private readonly List<SubscriptionHistory> _history = new();

    public IReadOnlyCollection<SubscriptionHistory> History
        => _history.AsReadOnly();

    public DateTimeOffset? LastChangedAt { get; private set; }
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
    DateTimeOffset activatedAt,
    Guid? changedBy = null)
    {
        if (Status != SubscriptionStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft subscriptions can be activated.");
        }

        ValidateTimestamp(activatedAt);
        ValidateHistoryContext(changedBy, activatedAt);

        var previousStatus = Status;
        var previousAmount = TotalAmount;
        var previousFeatures = CreateFeatureSnapshot();

        ApplyFeatureSelection(selectedFeatures, activatedAt);

        Status = SubscriptionStatus.Active;
        StartDate = activatedAt.ToUniversalTime();

        RecordHistory(
            SubscriptionAction.Activated,
            previousStatus,
            previousAmount,
            previousFeatures,
            changedBy,
            activatedAt);
    }

    public void Resubscribe(IEnumerable<Feature> features, DateTimeOffset now, Guid changedBy)
    {
        if (Status != SubscriptionStatus.Cancelled)
            throw new InvalidOperationException("Only cancelled plans can be restarted.");
        ValidateChangeTime(now);
        ValidateHistoryContext(changedBy, now);
        var previous = CreateFeatureSnapshot();
        var amount = TotalAmount;
        ApplyFeatureSelection(features, now);
        Status = SubscriptionStatus.Active;
        StartDate = now.ToUniversalTime();
        EndDate = CancelledAt = null;
        RecordHistory(SubscriptionAction.Activated, SubscriptionStatus.Cancelled,
            amount, previous, changedBy, now);
    }

    public void ChangeFeatures(
    IEnumerable<Feature> selectedFeatures,
    DateTimeOffset changedAt,
    Guid? changedBy = null)
    {
        EnsureActiveSubscription();

        ValidateChangeTime(changedAt);
        ValidateHistoryContext(changedBy, changedAt);

        ArgumentNullException.ThrowIfNull(selectedFeatures);

        var features = selectedFeatures.ToList();

        ValidateFeatureSelection(features);

        var currentFeatureIds = _items
            .Where(item => item.IsActive)
            .Select(item => item.FeatureId)
            .ToHashSet();

        var selectedFeatureIds = features
            .Select(feature => feature.Id)
            .ToHashSet();

        if (currentFeatureIds.SetEquals(selectedFeatureIds))
        {
            return;
        }

        var previousStatus = Status;
        var previousAmount = TotalAmount;
        var previousFeatures = CreateFeatureSnapshot();

        ApplyFeatureSelection(features, changedAt);

        var action = TotalAmount.CompareTo(previousAmount) switch
        {
            > 0 => SubscriptionAction.Upgraded,
            < 0 => SubscriptionAction.Downgraded,
            _ => SubscriptionAction.FeaturesChanged
        };

        RecordHistory(
            action,
            previousStatus,
            previousAmount,
            previousFeatures,
            changedBy,
            changedAt);
    }

    public void Pause(
    DateTimeOffset pausedAt,
    Guid? changedBy = null)
    {
        EnsureActiveSubscription();

        ValidateChangeTime(pausedAt);
        ValidateHistoryContext(changedBy, pausedAt);

        var previousStatus = Status;
        var previousAmount = TotalAmount;
        var previousFeatures = CreateFeatureSnapshot();

        Status = SubscriptionStatus.Paused;
        PausedAt = pausedAt.ToUniversalTime();

        RecordHistory(
            SubscriptionAction.Paused,
            previousStatus,
            previousAmount,
            previousFeatures,
            changedBy,
            pausedAt);
    }

    public void Resume(
    DateTimeOffset resumedAt,
    Guid? changedBy = null)
    {
        if (Status != SubscriptionStatus.Paused)
        {
            throw new InvalidOperationException(
                "Only paused subscriptions can be resumed.");
        }

        ValidateChangeTime(resumedAt);
        ValidateHistoryContext(changedBy, resumedAt);

        if (PausedAt.HasValue &&
            resumedAt < PausedAt.Value)
        {
            throw new InvalidOperationException(
                "Resume date cannot be before the pause date.");
        }

        var previousStatus = Status;
        var previousAmount = TotalAmount;
        var previousFeatures = CreateFeatureSnapshot();

        Status = SubscriptionStatus.Active;
        PausedAt = null;

        RecordHistory(
            SubscriptionAction.Resumed,
            previousStatus,
            previousAmount,
            previousFeatures,
            changedBy,
            resumedAt);
    }
    public void Cancel(
    DateTimeOffset cancelledAt,
    Guid? changedBy = null)
    {
        if (Status != SubscriptionStatus.Active &&
            Status != SubscriptionStatus.Paused)
        {
            throw new InvalidOperationException(
                "Only active or paused subscriptions can be cancelled.");
        }

        ValidateChangeTime(cancelledAt);
        ValidateHistoryContext(changedBy, cancelledAt);

        if (PausedAt.HasValue &&
            cancelledAt < PausedAt.Value)
        {
            throw new InvalidOperationException(
                "Cancellation cannot occur before the pause date.");
        }

        var previousStatus = Status;
        var previousAmount = TotalAmount;
        var previousFeatures = CreateFeatureSnapshot();

        foreach (var item in _items.Where(item => item.IsActive))
        {
            item.Deactivate(cancelledAt);
        }

        Status = SubscriptionStatus.Cancelled;

        CancelledAt = cancelledAt.ToUniversalTime();
        EndDate = cancelledAt.ToUniversalTime();

        PausedAt = null;
        TotalAmount = 0m;

        RecordHistory(
            SubscriptionAction.Cancelled,
            previousStatus,
            previousAmount,
            previousFeatures,
            changedBy,
            cancelledAt);
    }
    public PricingPreview PreviewPricing(
    IEnumerable<Feature> selectedFeatures,
    DateTimeOffset calculatedAt)
    {
        if (Status != SubscriptionStatus.Draft &&
            Status != SubscriptionStatus.Active)
        {
            throw new InvalidOperationException(
                "Pricing preview is available only for draft " +
                "or active subscriptions.");
        }

        ValidateTimestamp(calculatedAt);

        if (Status == SubscriptionStatus.Active)
        {
            ValidateChangeTime(calculatedAt);

            ValidateHistoryContext(null, calculatedAt);
        }

        return BuildPricingPlan(
            selectedFeatures,
            calculatedAt).Preview;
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
    private (
    PricingPreview Preview,
    List<SubscriptionItem> NewItems,
    List<SubscriptionItem> RemovedItems
) BuildPricingPlan(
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

        var previewItems = new List<PricingPreviewItem>();

        var newItems = new List<SubscriptionItem>();

        foreach (var feature in features)
        {
            if (activeItems.TryGetValue(
                feature.Id,
                out var existingItem))
            {
                previewItems.Add(
                    new PricingPreviewItem(
                        feature.Id,
                        existingItem.FeaturePriceId,
                        feature.Code,
                        feature.Name,
                        existingItem.UnitPrice,
                        FeatureChangeType.Retained));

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

            var newItem = new SubscriptionItem(
                TenantId,
                Id,
                feature,
                price,
                effectiveAt);

            newItems.Add(newItem);

            previewItems.Add(
                new PricingPreviewItem(
                    feature.Id,
                    price.Id,
                    feature.Code,
                    feature.Name,
                    price.Amount,
                    FeatureChangeType.Added));
        }

        var removedItems = activeItems.Values
            .Where(item => !selectedIds.Contains(item.FeatureId))
            .ToList();

        foreach (var removedItem in removedItems)
        {
            previewItems.Add(
                new PricingPreviewItem(
                    removedItem.FeatureId,
                    removedItem.FeaturePriceId,
                    removedItem.Feature.Code,
                    removedItem.Feature.Name,
                    removedItem.UnitPrice,
                    FeatureChangeType.Removed));
        }

        var preview = new PricingPreview(
            TotalAmount,
            Currency,
            BillingCycle,
            effectiveAt,
            previewItems);

        return (preview, newItems, removedItems);
    }
    private void ApplyFeatureSelection(
    IEnumerable<Feature> selectedFeatures,
    DateTimeOffset effectiveAt)
    {
        var plan = BuildPricingPlan(
            selectedFeatures,
            effectiveAt);

        foreach (var item in plan.RemovedItems)
        {
            item.Deactivate(effectiveAt);
        }

        _items.AddRange(plan.NewItems);

        TotalAmount = plan.Preview.NewAmount;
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

        // A cyclic bundle cannot grant usable entitlements even if every ID is selected.
        var byId = features.ToDictionary(f => f.Id);
        var visiting = new HashSet<Guid>();
        var complete = new HashSet<Guid>();
        void Visit(Guid id)
        {
            if (complete.Contains(id)) return;
            if (!visiting.Add(id))
                throw new InvalidOperationException("Circular feature dependencies are not allowed.");
            foreach (var dependency in byId[id].Dependencies)
                Visit(dependency.RequiredFeatureId);
            visiting.Remove(id);
            complete.Add(id);
        }
        foreach (var id in selectedIds) Visit(id);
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
    private List<SubscriptionFeatureSnapshot> CreateFeatureSnapshot()
    {
        return _items
            .Where(item => item.IsActive)
            .Select(item => new SubscriptionFeatureSnapshot(
                item.FeatureId,
                item.FeaturePriceId,
                item.Feature.Code,
                item.Feature.Name,
                item.UnitPrice))
            .OrderBy(item => item.FeatureCode, StringComparer.Ordinal)
            .ToList();
    }
    private void ValidateHistoryContext(
    Guid? changedBy,
    DateTimeOffset changedAt)
    {
        if (changedBy == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid user ID.",
                nameof(changedBy));
        }

        if (LastChangedAt.HasValue &&
            changedAt < LastChangedAt.Value)
        {
            throw new InvalidOperationException(
                "Operation cannot precede the last subscription change.");
        }
    }
    private void RecordHistory(
    SubscriptionAction action,
    SubscriptionStatus previousStatus,
    decimal previousAmount,
    IReadOnlyCollection<SubscriptionFeatureSnapshot> previousFeatures,
    Guid? changedBy,
    DateTimeOffset changedAt)
    {
        var currentFeatures = CreateFeatureSnapshot();

        var history = new SubscriptionHistory(
            TenantId,
            Id,
            action,
            previousStatus,
            Status,
            previousAmount,
            TotalAmount,
            Currency,
            BillingCycle,
            previousFeatures,
            currentFeatures,
            changedBy,
            changedAt);

        _history.Add(history);

        LastChangedAt = changedAt.ToUniversalTime();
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