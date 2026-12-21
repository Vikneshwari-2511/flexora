using System.Text.RegularExpressions;
using Flexora.Domain.Common;
using Flexora.Domain.Enums;

namespace Flexora.Domain.Entities.Tenants;

public class Tenant : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public TenantStatus Status { get; private set; }

    public DateTimeOffset? DeactivatedAt { get; private set; }

    private readonly List<TenantMember> _members = new();

    public IReadOnlyCollection<TenantMember> Members
        => _members.AsReadOnly();

    private Tenant()
    {
        // Required for EF Core materialization.
    }

    public Tenant(string name, string slug)
    {
        SetName(name);
        SetSlug(slug);

        Status = TenantStatus.Pending;
    }

    public void UpdateName(string name)
    {
        SetName(name);
    }

    public void Activate()
    {
        if (Status == TenantStatus.Active)
        {
            throw new InvalidOperationException(
                "Tenant is already active.");
        }

        Status = TenantStatus.Active;
        DeactivatedAt = null;
    }

    public void Suspend()
    {
        if (Status != TenantStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active tenants can be suspended.");
        }

        Status = TenantStatus.Suspended;
    }

    public void Deactivate()
    {
        if (Status == TenantStatus.Deactivated)
        {
            throw new InvalidOperationException(
                "Tenant is already deactivated.");
        }

        Status = TenantStatus.Deactivated;
        DeactivatedAt = DateTimeOffset.UtcNow;
    }

    public TenantMember AddMember(Guid userId, TenantRole role)
    {
        if (_members.Any(member => member.UserId == userId))
        {
            throw new InvalidOperationException(
                "User is already a member of this tenant.");
        }

        var member = new TenantMember(Id, userId, role);

        _members.Add(member);

        return member;
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Business name is required.", nameof(name));
        }

        name = name.Trim();

        if (name.Length > 150)
        {
            throw new ArgumentException(
                "Business name cannot exceed 150 characters.",
                nameof(name));
        }

        Name = name;
    }

    private void SetSlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ArgumentException(
                "Business slug is required.", nameof(slug));
        }

        slug = slug.Trim().ToLowerInvariant();

        if (slug.Length > 100 ||
            !Regex.IsMatch(slug, @"^[a-z0-9]+(-[a-z0-9]+)*$"))
        {
            throw new ArgumentException(
                "Invalid business slug.", nameof(slug));
        }

        Slug = slug;
    }
}