using Flexora.Domain.Common;

namespace Flexora.Domain.Entities.Subscriptions;

public class FeatureDependency : AuditableEntity
{
    public Guid FeatureId { get; private set; }

    public Guid RequiredFeatureId { get; private set; }

    public Feature Feature { get; private set; } = null!;

    public Feature RequiredFeature { get; private set; } = null!;

    private FeatureDependency()
    {
    }

    internal FeatureDependency(
        Guid featureId,
        Guid requiredFeatureId)
    {
        if (featureId == Guid.Empty)
        {
            throw new ArgumentException(
                "Feature ID is required.",
                nameof(featureId));
        }

        if (requiredFeatureId == Guid.Empty)
        {
            throw new ArgumentException(
                "Required feature ID is required.",
                nameof(requiredFeatureId));
        }

        if (featureId == requiredFeatureId)
        {
            throw new InvalidOperationException(
                "A feature cannot depend on itself.");
        }

        FeatureId = featureId;
        RequiredFeatureId = requiredFeatureId;
    }
}