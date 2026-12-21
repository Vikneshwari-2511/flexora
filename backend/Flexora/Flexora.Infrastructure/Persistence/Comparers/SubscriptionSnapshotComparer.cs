using Flexora.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Flexora.Infrastructure.Persistence.Comparers;

public sealed class SubscriptionSnapshotComparer
    : ValueComparer<List<SubscriptionFeatureSnapshot>>
{
    public SubscriptionSnapshotComparer()
        : base(
            (first, second) => AreEqual(first, second),

            snapshots => CalculateHashCode(snapshots),

            snapshots => snapshots.ToList())
    {
    }

    private static bool AreEqual(
        List<SubscriptionFeatureSnapshot>? first,
        List<SubscriptionFeatureSnapshot>? second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first is null || second is null)
        {
            return false;
        }

        return first.SequenceEqual(second);
    }

    private static int CalculateHashCode(
        List<SubscriptionFeatureSnapshot> snapshots)
    {
        var hash = new HashCode();

        foreach (var snapshot in snapshots)
        {
            hash.Add(snapshot);
        }

        return hash.ToHashCode();
    }
}