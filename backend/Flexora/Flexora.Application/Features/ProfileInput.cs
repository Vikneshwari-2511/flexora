using System.ComponentModel.DataAnnotations;
using Flexora.Domain.Entities.Businesses;
using Flexora.Domain.ValueObjects;

namespace Flexora.Application.Features;

public sealed class ProfileInput
{
    [Required, MaxLength(150)] public required string Name { get; init; }
    public required Guid CategoryId { get; init; }
    public string? Description { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    [RegularExpression(@"^\+?[1-9][0-9]{6,14}$")]
    public string? WhatsAppNumber { get; init; }
    public AddressInput? Address { get; init; }
    public LinksInput? SocialLinks { get; init; }
    [Required] public required string TimeZone { get; init; }
    [Required, MaxLength(7)] public required HoursInput[] WorkingHours { get; init; }

    public sealed record AddressInput(string? AddressLine, string? City, string? State, string? Country, string? PostalCode);
    public sealed record LinksInput(string? Instagram, string? Facebook, string? YouTube, string? LinkedIn, string? Website);
    public sealed record HoursInput(DayOfWeek Day, TimeOnly? OpeningTime, TimeOnly? ClosingTime, bool IsClosed);

    public void Apply(BusinessProfile profile)
    {
        profile.Tenant.UpdateName(Name);
        profile.ChangeCategory(CategoryId);
        profile.UpdateDescription(Description);
        profile.UpdateContactInformation(Email, Phone, WhatsAppNumber);
        profile.UpdateTimeZone(TimeZone);
        profile.UpdateAddress(Address is { } a
            ? new BusinessAddress(a.AddressLine, a.City, a.State, a.Country, a.PostalCode) : null);
        profile.UpdateSocialLinks(SocialLinks is { } s
            ? new SocialLinks(s.Instagram, s.Facebook, s.YouTube, s.LinkedIn, s.Website) : null);
        profile.SetWorkingHours(WorkingHours.Select(h => h is null
            ? throw new ArgumentException("Missing working day.")
            : new WorkingHours(h.Day, h.OpeningTime, h.ClosingTime, h.IsClosed)));
    }
}
