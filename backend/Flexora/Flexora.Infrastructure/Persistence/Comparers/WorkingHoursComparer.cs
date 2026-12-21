using Flexora.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Flexora.Infrastructure.Persistence.Comparers;

public sealed class WorkingHoursComparer
    : ValueComparer<List<WorkingHours>>
{
    public WorkingHoursComparer()
        : base(
            (first, second) =>
                AreEqual(first, second),

            value =>
                CalculateHashCode(value),

            value =>
                value.ToList())
    {
    }

    private static bool AreEqual(
        List<WorkingHours>? first,
        List<WorkingHours>? second)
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
        List<WorkingHours> value)
    {
        var hash = new HashCode();

        foreach (var item in value)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}