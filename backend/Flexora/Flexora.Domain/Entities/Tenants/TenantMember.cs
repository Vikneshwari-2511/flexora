using Flexora.Domain.Common;
using Flexora.Domain.Enums;
using Flexora.Domain.Interfaces;

namespace Flexora.Domain.Entities.Tenants;

public class TenantMember : AuditableEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }

    public Guid UserId { get; private set; }

    public TenantRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public Tenant Tenant { get; private set; } = null!;

    private TenantMember()
    {
        // Required for EF Core materialization.
    }

    internal TenantMember(
        Guid tenantId,
        Guid userId,
        TenantRole role)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID is required.", nameof(tenantId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "User ID is required.", nameof(userId));
        }

        ValidateRole(role);

        TenantId = tenantId;
        UserId = userId;
        Role = role;
        IsActive = true;
        JoinedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeRole(TenantRole role)
    {
        ValidateRole(role);

        Role = role;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static void ValidateRole(TenantRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(
                nameof(role), "Invalid tenant role.");
        }
    }
}