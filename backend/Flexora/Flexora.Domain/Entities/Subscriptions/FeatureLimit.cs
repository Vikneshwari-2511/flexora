using System.Text.RegularExpressions;
using Flexora.Domain.Common;
using Flexora.Domain.Enums;

namespace Flexora.Domain.Entities.Subscriptions;

public class FeatureLimit : AuditableEntity
{
    public Guid FeatureId { get; private set; }

    public string LimitCode { get; private set; } = string.Empty;

    public long LimitValue { get; private set; }

    public FeatureLimitUnit Unit { get; private set; }

    public Feature Feature { get; private set; } = null!;

    private FeatureLimit()
    {
    }

    internal FeatureLimit(
        Guid featureId,
        string limitCode,
        long limitValue,
        FeatureLimitUnit unit)
    {
        if (featureId == Guid.Empty)
        {
            throw new ArgumentException(
                "Feature ID is required.",
                nameof(featureId));
        }

        FeatureId = featureId;

        LimitCode = NormalizeLimitCode(limitCode);

        SetUnit(unit);

        UpdateLimitValue(limitValue);
    }

    public void UpdateLimitValue(long limitValue)
    {
        if (limitValue < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(limitValue),
                "Limit value cannot be negative.");
        }

        LimitValue = limitValue;
    }

    public bool CanConsume(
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

        return currentUsage <= LimitValue &&
               requestedQuantity <= LimitValue - currentUsage;
    }

    public long GetRemainingLimit(long currentUsage)
    {
        if (currentUsage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentUsage));
        }

        return Math.Max(0L, LimitValue - currentUsage);
    }

    private void SetUnit(FeatureLimitUnit unit)
    {
        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentOutOfRangeException(
                nameof(unit),
                "Invalid feature limit unit.");
        }

        Unit = unit;
    }

    private static string NormalizeLimitCode(string limitCode)
    {
        if (string.IsNullOrWhiteSpace(limitCode))
        {
            throw new ArgumentException(
                "Limit code is required.",
                nameof(limitCode));
        }

        limitCode = limitCode.Trim().ToUpperInvariant();

        if (limitCode.Length > 60 ||
            !Regex.IsMatch(limitCode, @"^[A-Z0-9]+(_[A-Z0-9]+)*$"))
        {
            throw new ArgumentException(
                "Invalid limit code.",
                nameof(limitCode));
        }

        return limitCode;
    }
}