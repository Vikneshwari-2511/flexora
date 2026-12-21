using Flexora.Application.Features.Subscriptions.DTOs;

namespace Flexora.Application.Features.Subscriptions.Interfaces;

public interface IFeatureAccessService
{
    Task<FeatureAccessResult> CheckFeatureAccessAsync(
        string featureCode,
        CancellationToken cancellationToken = default);

    Task<FeatureAccessResult> CheckUsageLimitAsync(
        string featureCode,
        string limitCode,
        long requestedQuantity = 1,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> GetEnabledFeaturesAsync(
        CancellationToken cancellationToken = default);
}