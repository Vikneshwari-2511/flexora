namespace Flexora.Application.Features.Subscriptions.DTOs;

public sealed record FeatureAccessResult
{
    public required bool IsAllowed { get; init; }

    public required string FeatureCode { get; init; }

    public string? ReasonCode { get; init; }

    public string? Message { get; init; }

    public long? MaximumLimit { get; init; }

    public long? CurrentUsage { get; init; }

    public long? RemainingLimit { get; init; }

    public bool UpgradeAvailable { get; init; }
}