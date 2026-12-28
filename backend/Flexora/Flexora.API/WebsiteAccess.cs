using Flexora.Application.Common.Interfaces;
using Flexora.Domain.Constants;
using Flexora.Domain.Entities.Tenants;
using Flexora.Domain.Enums;
using Flexora.Domain.Services;
using Flexora.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class WebsiteAccess(FlexoraDbContext db, CurrentTenantService current, ICurrentUserService user)
{
    public async Task<bool> BindMemberAsync(Guid id, CancellationToken ct)
    {
        var userId = user.GetRequiredUserId();
        var member = await db.TenantMembers.IgnoreQueryFilters()
            .Where(m => m.TenantId == id && m.UserId == userId && m.IsActive &&
                m.Tenant.Status == TenantStatus.Active)
            .Select(m => new { m.Role, m.Tenant.Slug }).SingleOrDefaultAsync(ct);
        if (member is null) return false;
        current.Bind(id, member.Slug, member.Role);
        return true;
    }

    public async Task<bool> CanPublishAsync(Tenant tenant, CancellationToken ct) =>
        (await MediaPlanAsync(tenant, ct)).Enabled;

    public async Task<(bool Enabled, int Limit, int CatalogueLimit, bool Payment, bool Booking, bool Advanced)> MediaPlanAsync(Tenant tenant, CancellationToken ct)
    {
        // Public requests have no membership. Never bind a public visitor as a tenant user.
        var query = db.Subscriptions.AsNoTracking();
        if (!current.HasTenant) query = query.IgnoreQueryFilters();
        var subscription = await query.Where(s => s.TenantId == tenant.Id)
            .Include(s => s.Items).ThenInclude(i => i.Feature).ThenInclude(f => f.Dependencies)
            .Include(s => s.Items).ThenInclude(i => i.Feature).ThenInclude(f => f.Limits)
            .AsSplitQuery().SingleOrDefaultAsync(ct);
        var service = new FeatureEntitlementService();
        if (subscription == null || !service.HasFeatureAccess(tenant, subscription, FeatureCodes.Website))
            return (false, 0, 0,false,false,false);
        return (true, int.MaxValue,
            (int)Math.Min(int.MaxValue, service.GetEffectiveLimit(tenant, subscription,
                FeatureLimitCodes.MaxCatalogueItems, FeatureLimitUnit.Count)),
            service.HasFeatureAccess(tenant,subscription,FeatureCodes.OnlinePayment),
            service.HasFeatureAccess(tenant,subscription,FeatureCodes.AppointmentBooking),
            service.HasFeatureAccess(tenant,subscription,FeatureCodes.AdvancedAdmin));
    }
}
