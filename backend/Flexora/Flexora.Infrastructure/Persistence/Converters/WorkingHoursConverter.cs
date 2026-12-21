using System.Text.Json;
using System.Text.Json.Serialization;
using Flexora.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Flexora.Infrastructure.Persistence.Converters;

public sealed class WorkingHoursConverter
    : ValueConverter<List<WorkingHours>, string>
{
    private static readonly JsonSerializerOptions Options =
        CreateOptions();

    public WorkingHoursConverter()
        : base(
            value => Serialize(value),
            value => Deserialize(value))
    {
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(
            JsonSerializerDefaults.Web);

        options.Converters.Add(
            new JsonStringEnumConverter());

        return options;
    }

    private static string Serialize(
        List<WorkingHours> value)
    {
        return JsonSerializer.Serialize(value, Options);
    }

    private static List<WorkingHours> Deserialize(
        string value)
    {
        return JsonSerializer.Deserialize<List<WorkingHours>>(
            value,
            Options)
            ?? throw new JsonException(
                "Unable to deserialize business working hours.");
    }
}