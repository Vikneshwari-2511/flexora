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

// Remains empty until the onboarding or verified membership workflow binds a tenant.
internal sealed class CurrentTenantService : ICurrentTenantService
{
    public Guid? TenantId { get; private set; }
    public string? TenantSlug { get; private set; }
    public TenantRole? Role { get; private set; }
    public bool HasTenant => TenantId.HasValue;
    public Guid GetRequiredTenantId() => TenantId ?? throw new TenantAccessException();
}
