using System.Security.Claims;
using Flexora.Application.Common.Exceptions;
using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Enums;

internal sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public Guid? UserId => IsAuthenticated &&
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        && id != Guid.Empty ? id : null;
    public string? Email => IsAuthenticated ? Principal?.FindFirstValue(ClaimTypes.Email) : null;
    public bool IsInRole(string role) => IsAuthenticated && Principal!.IsInRole(role);
    public Guid GetRequiredUserId() => UserId ?? throw new UnauthorizedAccessException();
}


public sealed class CurrentTenantService : ICurrentTenantService
{
    internal void Bind(Guid id, string slug, TenantRole role)
    {
        if (HasTenant || id == Guid.Empty) throw new TenantAccessException();
        TenantId = id;
        TenantSlug = slug;
        Role = role;
    }

    internal void BindWithoutMembership(Guid id, string slug)
    {
        if (HasTenant || id == Guid.Empty) throw new TenantAccessException();
        TenantId = id;
        TenantSlug = slug;
    }

    public Guid? TenantId { get; private set; }
    public string? TenantSlug { get; private set; }
    public TenantRole? Role { get; private set; }
    public bool HasTenant => TenantId.HasValue;
    public Guid GetRequiredTenantId() => TenantId ?? throw new TenantAccessException();
}
