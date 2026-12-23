namespace Flexora.Domain.ValueObjects;

public sealed record BusinessAddress
{
    // Distinguishes an optional address from a missing one when every field is nullable.
    private bool IsPresent { get; init; } = true;

    public string? AddressLine { get; private init; }

    public string? City { get; private init; }

    public string? State { get; private init; }

    public string? Country { get; private init; }

    public string? PostalCode { get; private init; }

    public BusinessAddress(
        string? addressLine,
        string? city,
        string? state,
        string? country,
        string? postalCode)
    {
        AddressLine = Normalize(addressLine, 500);
        City = Normalize(city, 100);
        State = Normalize(state, 100);
        Country = Normalize(country, 100);
        PostalCode = Normalize(postalCode, 15);
    }

    private static string? Normalize(
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim();

        if (value.Length > maxLength)
        {
            throw new ArgumentException(
                $"Value cannot exceed {maxLength} characters.");
        }

        return value;
    }
}