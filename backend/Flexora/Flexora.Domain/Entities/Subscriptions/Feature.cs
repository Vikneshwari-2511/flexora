using System.Text.RegularExpressions;
using Flexora.Domain.Common;
using Flexora.Domain.Enums;

namespace Flexora.Domain.Entities.Subscriptions;

public class Feature : AuditableEntity
{
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public FeatureCategory Category { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsBaseFeature { get; private set; }

    public int DisplayOrder { get; private set; }

    private readonly List<FeaturePrice> _prices = new();

    public IReadOnlyCollection<FeaturePrice> Prices
        => _prices.AsReadOnly();

    private Feature()
    {
    }

    public Feature(
        string code,
        string name,
        FeatureCategory category,
        bool isBaseFeature = false,
        int displayOrder = 0)
    {
        SetCode(code);
        UpdateName(name);
        UpdateCategory(category);
        UpdateDisplayOrder(displayOrder);

        IsBaseFeature = isBaseFeature;
        IsActive = false;
    }

    public void UpdateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Feature name is required.",
                nameof(name));
        }

        name = name.Trim();

        if (name.Length > 100)
        {
            throw new ArgumentException(
                "Feature name cannot exceed 100 characters.",
                nameof(name));
        }

        Name = name;
    }

    public void UpdateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;
            return;
        }

        description = description.Trim();

        if (description.Length > 1000)
        {
            throw new ArgumentException(
                "Description cannot exceed 1000 characters.",
                nameof(description));
        }

        Description = description;
    }

    public void UpdateCategory(FeatureCategory category)
    {
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(
                nameof(category),
                "Invalid feature category.");
        }

        Category = category;
    }

    public void UpdateDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayOrder),
                "Display order cannot be negative.");
        }

        DisplayOrder = displayOrder;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public FeaturePrice AddPrice(
        decimal amount,
        BillingCycle billingCycle,
        DateTimeOffset effectiveFrom,
        DateTimeOffset? effectiveTo = null,
        string currency = "INR")
    {
        var price = new FeaturePrice(
            Id,
            amount,
            billingCycle,
            effectiveFrom,
            effectiveTo,
            currency);

        var hasOverlap = _prices.Any(existing =>
            existing.BillingCycle == price.BillingCycle &&
            existing.Currency == price.Currency &&
            existing.Overlaps(
                price.EffectiveFrom,
                price.EffectiveTo));

        if (hasOverlap)
        {
            throw new InvalidOperationException(
                "An overlapping price already exists.");
        }

        _prices.Add(price);

        return price;
    }

    public FeaturePrice? GetEffectivePrice(
        BillingCycle billingCycle,
        DateTimeOffset asOf,
        string currency = "INR")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        var normalizedCurrency =
            currency.Trim().ToUpperInvariant();

        return _prices.SingleOrDefault(price =>
            price.BillingCycle == billingCycle &&
            price.Currency == normalizedCurrency &&
            price.IsEffective(asOf));
    }

    public void ChangePrice(
        decimal newAmount,
        BillingCycle billingCycle,
        DateTimeOffset effectiveFrom,
        string currency = "INR")
    {
        var currentPrice = GetEffectivePrice(
            billingCycle,
            effectiveFrom,
            currency);

        if (currentPrice is null)
        {
            throw new InvalidOperationException(
                "No existing price found for the selected period.");
        }

        if (effectiveFrom <= currentPrice.EffectiveFrom)
        {
            throw new InvalidOperationException(
                "New price must start after the existing price.");
        }

        var newPrice = new FeaturePrice(
            Id,
            newAmount,
            billingCycle,
            effectiveFrom,
            currentPrice.EffectiveTo,
            currency);

        currentPrice.EndAt(effectiveFrom);

        _prices.Add(newPrice);
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "Feature code is required.",
                nameof(code));
        }

        code = code.Trim().ToUpperInvariant();

        if (code.Length > 60 ||
            !Regex.IsMatch(code, @"^[A-Z0-9]+(_[A-Z0-9]+)*$"))
        {
            throw new ArgumentException(
                "Invalid feature code.",
                nameof(code));
        }

        Code = code;
    }
}