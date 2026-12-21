using Flexora.Domain.Common;
using Flexora.Domain.Enums;
using Flexora.Domain.Interfaces;
using Flexora.Domain.ValueObjects;

namespace Flexora.Domain.Entities.Subscriptions;

public class SubscriptionHistory : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }

    public Guid SubscriptionId { get; private set; }

    public SubscriptionAction Action { get; private set; }

    public SubscriptionStatus PreviousStatus { get; private set; }

    public SubscriptionStatus NewStatus { get; private set; }

    public decimal PreviousAmount { get; private set; }

    public decimal NewAmount { get; private set; }

    public decimal AmountDifference
        => NewAmount - PreviousAmount;

    public string Currency { get; private set; } = string.Empty;

    public BillingCycle BillingCycle { get; private set; }

    public Guid? ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    private List<SubscriptionFeatureSnapshot> _previousFeatures = new();

    private List<SubscriptionFeatureSnapshot> _newFeatures = new();

    public IReadOnlyCollection<SubscriptionFeatureSnapshot>
        PreviousFeatures => _previousFeatures.AsReadOnly();

    public IReadOnlyCollection<SubscriptionFeatureSnapshot>
        NewFeatures => _newFeatures.AsReadOnly();

    public Subscription Subscription
    { get; private set; } = null!;

    private SubscriptionHistory()
    {
    }

    internal SubscriptionHistory(
        Guid tenantId,
        Guid subscriptionId,
        SubscriptionAction action,
        SubscriptionStatus previousStatus,
        SubscriptionStatus newStatus,
        decimal previousAmount,
        decimal newAmount,
        string currency,
        BillingCycle billingCycle,
        IEnumerable<SubscriptionFeatureSnapshot> previousFeatures,
        IEnumerable<SubscriptionFeatureSnapshot> newFeatures,
        Guid? changedBy,
        DateTimeOffset changedAt)
    {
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

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(
                nameof(action));
        }

        if (!Enum.IsDefined(previousStatus) ||
            !Enum.IsDefined(newStatus))
        {
            throw new ArgumentException(
                "Invalid subscription status.");
        }

        if (!Enum.IsDefined(billingCycle))
        {
            throw new ArgumentOutOfRangeException(
                nameof(billingCycle));
        }

        if (previousAmount < 0 || newAmount < 0)
        {
            throw new ArgumentException(
                "Subscription amounts cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException(
                "Currency is required.",
                nameof(currency));
        }

        if (changedAt == default)
        {
            throw new ArgumentException(
                "Change timestamp is required.",
                nameof(changedAt));
        }

        if (changedBy == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid user ID.",
                nameof(changedBy));
        }

        ArgumentNullException.ThrowIfNull(previousFeatures);
        ArgumentNullException.ThrowIfNull(newFeatures);

        TenantId = tenantId;
        SubscriptionId = subscriptionId;

        Action = action;

        PreviousStatus = previousStatus;
        NewStatus = newStatus;

        PreviousAmount = previousAmount;
        NewAmount = newAmount;

        Currency = currency;
        BillingCycle = billingCycle;

        _previousFeatures = previousFeatures.ToList();
        _newFeatures = newFeatures.ToList();

        ChangedBy = changedBy;
        ChangedAt = changedAt.ToUniversalTime();
    }
}