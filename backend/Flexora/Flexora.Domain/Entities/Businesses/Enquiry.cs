using System.Net.Mail;
using System.Text.RegularExpressions;
using Flexora.Domain.Common;
using Flexora.Domain.Interfaces;

namespace Flexora.Domain.Entities.Businesses;

public enum EnquiryStatus { New, Contacted, Converted, Closed }

public sealed class Enquiry : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = "";
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string Message { get; private set; } = "";
    public Guid? ItemId { get; private set; }
    public string? ItemName { get; private set; }
    public EnquiryStatus Status { get; private set; } = EnquiryStatus.New;

    private Enquiry() { }

    public Enquiry(Guid tenantId, string name, string? email, string? phone, string message, CatalogueItem? item = null)
    {
        if (tenantId == Guid.Empty || (item != null && (item.TenantId != tenantId || !item.IsEnabled)))
            throw new ArgumentException("Invalid business or catalogue item.");
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            string.IsNullOrWhiteSpace(message) || message.Length > 2000)
            throw new ArgumentException("Enter a name and message within the allowed lengths.");
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (email == null && phone == null)
            throw new ArgumentException("Provide an email address or phone number.");
        if (email != null && (email.Length > 254 || !MailAddress.TryCreate(email, out var address) ||
            address.Address != email || !address.Host.Contains('.')))
            throw new ArgumentException("Invalid email address.");
        if (phone != null && !Regex.IsMatch(phone, @"^\+?[0-9]{7,15}$"))
            throw new ArgumentException("Invalid phone number.");
        TenantId = tenantId;
        Name = name.Trim();
        Email = email;
        Phone = phone;
        Message = message.Trim();
        ItemId = item?.Id;
        ItemName = item?.Name;
    }

    public void ChangeStatus(EnquiryStatus status)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        Status = status;
    }
}
