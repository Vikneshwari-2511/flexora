using System.Net.Mail;
using System.Text.RegularExpressions;
using Flexora.Domain.Common;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Interfaces;
using Flexora.Domain.ValueObjects;

namespace Flexora.Domain.Entities.Businesses;

public class BusinessProfile : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }

    public Guid BusinessCategoryId { get; private set; }

    public string Template { get; private set; } = "Classic";
    public string BrandColor { get; private set; } = "#006958";
    public string HeadingFont { get; private set; } = "Modern";
    public string? Headline { get; private set; }
    public string? TamilHeadline { get; private set; }
    public string? TamilDescription { get; private set; }
    public Guid? BannerId { get; private set; }

    public void Customize(string template, string brandColor, string headingFont,
        string? headline, string? tamilHeadline, string? tamilDescription, Guid? bannerId)
    {
        if (template is not ("Classic" or "Studio" or "Market") ||
            headingFont is not ("Modern" or "Editorial" or "Traditional"))
            throw new ArgumentException("Select a supported template and heading font.");
        if (brandColor == null || !Regex.IsMatch(brandColor, @"\A#[0-9a-fA-F]{6}\z"))
            throw new ArgumentException("Use a six-digit hex colour.");
        if (headline?.Length > 120 || tamilHeadline?.Length > 120 || tamilDescription?.Length > 2000)
            throw new ArgumentException("Headlines allow 120 characters and descriptions allow 2000.");
        if (bannerId.HasValue && !_gallery.Contains(bannerId.Value))
            throw new ArgumentException("Select a photo from this gallery.");
        Template = template;
        BrandColor = brandColor;
        HeadingFont = headingFont;
        Headline = headline?.Trim();
        TamilHeadline = tamilHeadline?.Trim();
        TamilDescription = tamilDescription?.Trim();
        BannerId = bannerId;
    }

    public bool IsPublished { get; private set; }

    public void Publish() => IsPublished = true;

    public void Unpublish() => IsPublished = false;

    public string? Description { get; private set; }

    public string? Email { get; private set; }

    public string? Phone { get; private set; }

    public string? WhatsAppNumber { get; private set; }

    public Guid? LogoMediaId { get; private set; }

    private List<Guid> _gallery = new();
    public IReadOnlyList<Guid> Gallery => _gallery.AsReadOnly();

    public void AddImage(Guid mediaId, long maximum)
    {
        if (mediaId == Guid.Empty || _gallery.Contains(mediaId) || LogoMediaId == mediaId)
            throw new ArgumentException("Invalid media ID.", nameof(mediaId));
        if (_gallery.Count >= maximum)
            throw new InvalidOperationException("Gallery limit reached.");
        _gallery.Add(mediaId);
    }

    public bool RemoveImage(Guid mediaId)
    {
        if (BannerId == mediaId) BannerId = null;
        return _gallery.Remove(mediaId);
    }

    public string TimeZone { get; private set; } = "Asia/Kolkata";

    public BusinessAddress? Address { get; private set; }

    public SocialLinks? SocialLinks { get; private set; }

    private List<WorkingHours> _workingHours = new();

    public IReadOnlyCollection<WorkingHours> WorkingHours
        => _workingHours.AsReadOnly();

    public Tenant Tenant { get; private set; } = null!;

    public BusinessCategory BusinessCategory
    { get; private set; } = null!;

    private BusinessProfile()
    {
    }

    public BusinessProfile(
        Guid tenantId,
        Guid businessCategoryId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID is required.",
                nameof(tenantId));
        }

        TenantId = tenantId;

        ChangeCategory(businessCategoryId);
    }

    public void ChangeCategory(Guid businessCategoryId)
    {
        if (businessCategoryId == Guid.Empty)
        {
            throw new ArgumentException(
                "Business category ID is required.",
                nameof(businessCategoryId));
        }

        BusinessCategoryId = businessCategoryId;
    }

    public void UpdateDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;
            return;
        }

        description = description.Trim();

        if (description.Length > 2000)
        {
            throw new ArgumentException(
                "Description cannot exceed 2000 characters.",
                nameof(description));
        }

        Description = description;
    }

    public void UpdateContactInformation(
        string? email,
        string? phone,
        string? whatsAppNumber)
    {
        var validatedEmail = ValidateEmail(email);
        var validatedPhone = ValidatePhone(phone);
        var validatedWhatsApp = ValidatePhone(whatsAppNumber);

        Email = validatedEmail;
        Phone = validatedPhone;
        WhatsAppNumber = validatedWhatsApp;
    }

    public void UpdateAddress(BusinessAddress? address)
    {
        Address = address;
    }

    public void UpdateSocialLinks(SocialLinks? socialLinks)
    {
        SocialLinks = socialLinks;
    }

    public void UpdateLogo(Guid mediaId)
    {
        if (mediaId == Guid.Empty || _gallery.Contains(mediaId))
        {
            throw new ArgumentException(
                "Media ID is required.",
                nameof(mediaId));
        }

        LogoMediaId = mediaId;
    }

    public void RemoveLogo()
    {
        LogoMediaId = null;
    }

    public void UpdateTimeZone(string timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            throw new ArgumentException(
                "Time zone is required.",
                nameof(timeZone));
        }

        timeZone = timeZone.Trim();

        if (timeZone.Length > 64 ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(
                timeZone, out _))
        {
            throw new ArgumentException(
                "Invalid time zone.",
                nameof(timeZone));
        }

        TimeZone = timeZone;
    }

    public void SetWorkingHours(
        IEnumerable<WorkingHours> workingHours)
    {
        ArgumentNullException.ThrowIfNull(workingHours);

        var hours = workingHours.ToList();

        if (hours.Any(hour => hour is null))
        {
            throw new ArgumentException(
                "Working hours cannot contain null entries.",
                nameof(workingHours));
        }

        if (hours.GroupBy(hour => hour.Day)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate working days are not allowed.",
                nameof(workingHours));
        }

        _workingHours.Clear();
        _workingHours.AddRange(hours);
    }

    private static string? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        email = email.Trim();

        if (email.Length > 254 ||
            !MailAddress.TryCreate(email, out var address) ||
            !string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Invalid email address.",
                nameof(email));
        }

        return email;
    }

    private static string? ValidatePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        phone = phone.Trim();

        if (!Regex.IsMatch(phone, @"^\+?[0-9]{7,15}$"))
        {
            throw new ArgumentException(
                "Phone number must contain 7 to 15 digits.",
                nameof(phone));
        }

        return phone;
    }
}