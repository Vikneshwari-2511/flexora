using System.Text.Json;
using Flexora.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Flexora.Infrastructure.Persistence.Converters;

public sealed class SubscriptionSnapshotConverter
    : ValueConverter<List<SubscriptionFeatureSnapshot>, string>
{
    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public SubscriptionSnapshotConverter()
        : base(
            snapshots => Serialize(snapshots),
            json => Deserialize(json))
    {
    }

    private static string Serialize(
        List<SubscriptionFeatureSnapshot> snapshots)
    {
        return JsonSerializer.Serialize(snapshots, Options);
    }

    private static List<SubscriptionFeatureSnapshot> Deserialize(
        string json)
    {
        return JsonSerializer.Deserialize<
            List<SubscriptionFeatureSnapshot>>(
                json,
                Options)
            ?? throw new JsonException(
                "Unable to deserialize subscription snapshots.");
    }
}