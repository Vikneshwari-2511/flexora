using Flexora.Domain.Enums;

namespace Flexora.Application.Common.Interfaces;

public interface ICurrentTenantService
{
    Guid? TenantId { get; }

    string? TenantSlug { get; }

    TenantRole? Role { get; }

    bool HasTenant { get; }

    Guid GetRequiredTenantId();
}