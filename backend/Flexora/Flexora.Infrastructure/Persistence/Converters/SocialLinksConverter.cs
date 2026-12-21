using System.Text.Json;
using Flexora.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Flexora.Infrastructure.Persistence.Converters;

public sealed class SocialLinksConverter
    : ValueConverter<SocialLinks, string>
{
    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public SocialLinksConverter()
        : base(
            value => Serialize(value),
            value => Deserialize(value))
    {
    }

    private static string Serialize(SocialLinks value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    private static SocialLinks Deserialize(string value)
    {
        return JsonSerializer.Deserialize<SocialLinks>(
            value,
            Options)
            ?? throw new JsonException(
                "Unable to deserialize business social links.");
    }
}